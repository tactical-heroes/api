using System.Collections.ObjectModel;

using PANiXiDA.Core.Application.Storage;
using PANiXiDA.Core.Application.Storage.Constants;
using PANiXiDA.Core.Application.Storage.Models;

using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Services;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Abstractions;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Domain.Files.ValueObjects;

using File = PANiXiDA.TacticalHeroes.FileManager.Domain.Files.File;

namespace PANiXiDA.TacticalHeroes.FileManager.UnitTests.Application.Files.Services;

public sealed class FileUploadCompletionServiceTests
{
    private readonly IFilesRepository _files = Substitute.For<IFilesRepository>();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();

    [Theory(DisplayName = "Upload completion should inspect the accepted version when the file is already ready")]
    [InlineData("valid")]
    [InlineData("missing")]
    [InlineData("different-size")]
    [InlineData("different-version")]
    public async Task CompleteUploadAsync_Should_InspectAcceptedVersion_When_TheFileIsAlreadyReady(string condition)
    {
        var ct = TestContext.Current.CancellationToken;
        var file = CreateReadyFile();
        FileMetadata? metadata = condition == "missing" ? null : new FileMetadata(
            ContentType: "text/plain",
            Size: condition == "different-size" ? 7 : 4,
            Metadata: ReadOnlyDictionary<string, string>.Empty,
            VersionId: condition == "different-version" ? "other" : "accepted");
        _storage.GetMetadataAsync(file.StorageKey.Value, "accepted", ct).Returns(metadata);

        var result = await CreateService().CompleteUploadAsync(file, ct);

        result.IsSuccess.ShouldBe(condition == "valid");
        file.Status.ShouldBe(FileStatus.Ready);
        file.VersionId!.Value.ShouldBe("accepted");
        file.Size!.Value.ShouldBe(4);
        _files.DidNotReceive().Update(file);
        await _storage.Received(1).GetMetadataAsync(file.StorageKey.Value, "accepted", ct);
        await _storage.DidNotReceive().GetMetadataAsync(file.StorageKey.Value, ct);
    }

    [Fact(DisplayName = "Content completion should reject the call when no operation is active")]
    public async Task CompleteContentUpdateAsync_Should_RejectCall_When_NoOperationIsActive()
    {
        var file = CreateReadyFile();

        var result = await CreateService().CompleteContentUpdateAsync(file, TestContext.Current.CancellationToken);

        result.ShouldHaveSingleError(ErrorType.Conflict, "File content upload is no longer available.");
        file.Status.ShouldBe(FileStatus.Ready);
        _storage.ReceivedCalls().ShouldBeEmpty();
        _files.DidNotReceive().Update(file);
    }

    [Fact(DisplayName = "Completion should preserve the new attempt when the operation changes during inspection")]
    public async Task CompleteContentUpdateAsync_Should_PreserveNewAttempt_When_TheOperationChangesDuringInspection()
    {
        var ct = TestContext.Current.CancellationToken;
        var file = CreateReadyFile();
        var previousAttempt = file.BeginContentUpdate().Value;
        _storage.GetMetadataAsync(file.StorageKey.Value, ct).Returns(_ =>
        {
            file.CancelContentUpdate(previousAttempt).IsSuccess.ShouldBeTrue();
            file.BeginContentUpdate().IsSuccess.ShouldBeTrue();
            return new FileMetadata(
                ContentType: "application/octet-stream",
                Size: 7,
                Metadata: new Dictionary<string, string>
                {
                    [FileMetadataNames.OperationAttemptId] = previousAttempt.Value.ToString()
                },
                VersionId: "stale-replacement");
        });

        var result = await CreateService().CompleteContentUpdateAsync(file, ct);

        result.ShouldHaveSingleError(ErrorType.Conflict, "File content upload is no longer available.");
        file.Status.ShouldBe(FileStatus.Updating);
        file.OperationAttemptId.ShouldNotBeNull();
        file.OperationAttemptId.ShouldNotBe(previousAttempt);
        file.VersionId!.Value.ShouldBe("accepted");
        file.ContentType!.Value.ShouldBe("text/plain");
        file.Size!.Value.ShouldBe(4);
        _files.DidNotReceive().Update(file);
    }

    private static File CreateReadyFile()
    {
        var file = File.Create(
            name: FileName.Create("original.txt").Value,
            type: FileType.Avatar,
            userId: null).Value;
        file.CompleteUpload(
            contentType: FileContentType.Create("text/plain").Value,
            size: FileSize.Create(4).Value,
            versionId: FileVersionId.Create("accepted").Value);
        return file;
    }

    private FileUploadCompletionService CreateService()
    {
        return new FileUploadCompletionService(
            filesRepository: _files,
            fileStorage: _storage,
            fileStorageVersionService: new FileStorageVersionService(_storage));
    }
}
