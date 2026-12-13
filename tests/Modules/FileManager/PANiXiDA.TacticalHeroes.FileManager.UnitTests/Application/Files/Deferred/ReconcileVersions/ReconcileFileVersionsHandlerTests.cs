using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute.ExceptionExtensions;

using PANiXiDA.Core.Application.Storage;
using PANiXiDA.Core.Application.Storage.Constants;
using PANiXiDA.Core.Application.Storage.Models;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Deferred.ReconcileVersions;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Deferred.ReconcileVersions;

public sealed class ReconcileFileVersionsHandlerTests
{
    private const string Key = "avatar/file";

    private readonly IFilesReadRepository _files = Substitute.For<IFilesReadRepository>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly ReconcileFileVersionsCommand _command = new(Guid.NewGuid(), Key, Guid.NewGuid());

    [Fact(DisplayName = "Version check should remove only replays when the same link is reused")]
    public async Task HandleAsync_Should_RemoveOnlyReplays_When_TheSameLinkIsReused()
    {
        var ct = TestContext.Current.CancellationToken;
        var active = Metadata("active");
        _files.GetReadyVersionIdAsync(_command.FileId, Key, ct).Returns("active");
        _storage.GetMetadataAsync(Key, "active", ct).Returns(active);
        _storage.GetMetadataAsync(Key, ct).Returns(Metadata("a"), Metadata("z"), active);

        var result = await CreateHandler().HandleAsync(_command, ct);

        result.IsSuccess.ShouldBeTrue();
        await _storage.Received(1).DeleteAsync(Key, "a", ct);
        await _storage.Received(1).DeleteAsync(Key, "z", ct);
        await _storage.Received(2).DeleteAsync(Key, Arg.Any<string>(), ct);
        await _storage.DidNotReceive().DeleteAsync(Key, ct);
    }

    [Fact(DisplayName = "Version check should stop when a later upload becomes current")]
    public async Task HandleAsync_Should_Stop_When_ALaterUploadBecomesCurrent()
    {
        var ct = TestContext.Current.CancellationToken;
        _files.GetReadyVersionIdAsync(_command.FileId, Key, ct).Returns("active");
        _storage.GetMetadataAsync(Key, "active", ct).Returns(Metadata("active"));
        _storage.GetMetadataAsync(Key, ct).Returns(Metadata("replay"), Metadata("new", Guid.NewGuid()));

        var result = await CreateHandler().HandleAsync(_command, ct);

        result.IsSuccess.ShouldBeTrue();
        await _storage.Received(1).DeleteAsync(Key, "replay", ct);
        await _storage.DidNotReceive().DeleteAsync(Key, "new", ct);
    }

    [Theory(DisplayName = "Version check should preserve content when the reservation changes")]
    [InlineData(null)]
    [InlineData("new")]
    [InlineData("replay")]
    public async Task HandleAsync_Should_PreserveContent_When_TheReservationChanges(string? next)
    {
        var ct = TestContext.Current.CancellationToken;
        _files.GetReadyVersionIdAsync(_command.FileId, Key, ct).Returns("active", next);
        _storage.GetMetadataAsync(Key, "active", ct).Returns(Metadata("active"));
        _storage.GetMetadataAsync(Key, ct).Returns(Metadata("replay"));

        var result = await CreateHandler().HandleAsync(_command, ct);

        result.IsSuccess.ShouldBeTrue();
        await _storage.DidNotReceive().DeleteAsync(Key, Arg.Any<string>(), ct);
    }

    [Theory(DisplayName = "Version check should skip storage when no ready version exists")]
    [InlineData(null)]
    [InlineData("null")]
    public async Task HandleAsync_Should_SkipStorage_When_NoReadyVersionExists(string? active)
    {
        var ct = TestContext.Current.CancellationToken;
        _files.GetReadyVersionIdAsync(_command.FileId, Key, ct).Returns(active);

        var result = await CreateHandler().HandleAsync(_command, ct);

        result.IsSuccess.ShouldBeTrue();
        _storage.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory(DisplayName = "Version check should preserve content when storage evidence is incomplete")]
    [InlineData("missing-head")]
    [InlineData("missing-active")]
    [InlineData("wrong-active")]
    [InlineData("unmarked")]
    [InlineData("invalid-marker")]
    [InlineData("unversioned")]
    public async Task HandleAsync_Should_PreserveContent_When_StorageEvidenceIsIncomplete(string scenario)
    {
        var ct = TestContext.Current.CancellationToken;
        _files.GetReadyVersionIdAsync(_command.FileId, Key, ct).Returns("active");
        FileMetadata? current = scenario switch
        {
            "missing-head" => null,
            "unmarked" => new FileMetadata("text/plain", 4, new Dictionary<string, string>(), "unmarked"),
            "invalid-marker" => new FileMetadata("text/plain", 4,
                new Dictionary<string, string> { [FileMetadataNames.OperationAttemptId] = "invalid" }, "unknown"),
            "unversioned" => Metadata("null"),
            _ => Metadata("replay")
        };
        _storage.GetMetadataAsync(Key, ct).Returns(current);
        FileMetadata? confirmed = scenario switch
        {
            "missing-active" => null,
            "wrong-active" => Metadata("other"),
            _ => Metadata("active")
        };
        _storage.GetMetadataAsync(Key, "active", ct).Returns(confirmed);

        var result = await CreateHandler().HandleAsync(_command, ct);

        result.IsSuccess.ShouldBeTrue();
        await _storage.DidNotReceive().DeleteAsync(Key, Arg.Any<string>(), ct);
    }

    [Fact(DisplayName = "Version check should avoid repeated deletes when storage returns a stale version")]
    public async Task HandleAsync_Should_AvoidRepeatedDeletes_When_StorageReturnsAStaleVersion()
    {
        var ct = TestContext.Current.CancellationToken;
        _files.GetReadyVersionIdAsync(_command.FileId, Key, ct).Returns("active");
        _storage.GetMetadataAsync(Key, "active", ct).Returns(Metadata("active"));
        _storage.GetMetadataAsync(Key, ct).Returns(Metadata("replay"));

        var result = await CreateHandler().HandleAsync(_command, ct);

        result.IsSuccess.ShouldBeTrue();
        await _storage.Received(1).DeleteAsync(Key, "replay", ct);
    }

    [Fact(DisplayName = "Version check should allow retry when deletion fails")]
    public async Task HandleAsync_Should_AllowRetry_When_DeletionFails()
    {
        var ct = TestContext.Current.CancellationToken;
        _files.GetReadyVersionIdAsync(_command.FileId, Key, ct).Returns("active");
        _storage.GetMetadataAsync(Key, "active", ct).Returns(Metadata("active"));
        _storage.GetMetadataAsync(Key, ct).Returns(Metadata("replay"));
        _storage.DeleteAsync(Key, "replay", ct).ThrowsAsync(new IOException());

        await Should.ThrowAsync<IOException>(() => CreateHandler().HandleAsync(_command, ct));

        await _storage.DidNotReceive().DeleteAsync(Key, "active", ct);
    }

    [Fact(DisplayName = "Version check should reject the command when the attempt is invalid")]
    public async Task HandleAsync_Should_RejectCommand_When_TheAttemptIsInvalid()
    {
        var command = _command with { OperationAttemptId = Guid.Empty };

        var result = await CreateHandler().HandleAsync(command, TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        _files.ReceivedCalls().ShouldBeEmpty();
        _storage.ReceivedCalls().ShouldBeEmpty();
    }

    private FileMetadata Metadata(string versionId, Guid? attemptId = null)
    {
        return new FileMetadata(
            "text/plain",
            4,
            new Dictionary<string, string>
            {
                [FileMetadataNames.OperationAttemptId] = (attemptId ?? _command.OperationAttemptId).ToString()
            },
            versionId);
    }

    private ReconcileFileVersionsHandler CreateHandler()
    {
        return new ReconcileFileVersionsHandler(_files, _storage, NullLogger<ReconcileFileVersionsHandler>.Instance);
    }
}
