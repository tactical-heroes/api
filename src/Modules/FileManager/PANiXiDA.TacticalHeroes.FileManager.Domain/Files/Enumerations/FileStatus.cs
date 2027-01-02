using PANiXiDA.Core.Domain.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Domain.Files.Enumerations;

public sealed partial class FileStatus : Enumeration<FileStatus>
{
    public const int MaxLength = 32;

    public static readonly FileStatus PendingUpload = new(1, nameof(PendingUpload));
    public static readonly FileStatus Ready = new(2, nameof(Ready));
    public static readonly FileStatus Deleting = new(3, nameof(Deleting));
    public static readonly FileStatus Updating = new(4, nameof(Updating));
    public static readonly FileStatus Relocating = new(5, nameof(Relocating));

    private FileStatus(int id, string name)
        : base(id, name)
    {
    }

    public static Result<FileStatus> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result.Failure<FileStatus>(
                Error.Validation("File status is required.")
                    .WithField(nameof(FileStatus)));
        }

        var normalizedValue = value.Trim();

        return TryFromName(normalizedValue, out var result) && result is not null
            ? Result.Success(result)
            : Result.Failure<FileStatus>(
                Error.Validation($"File status '{normalizedValue}' is invalid.")
                    .WithField(nameof(FileStatus)));
    }

    public bool CanEditMetadata()
    {
        return CanBeginDeletion() && this != Deleting;
    }

    public bool CanBeginDeletion()
    {
        return this != Relocating && this != Updating;
    }

    public bool CanReplaceContent()
    {
        return this == Ready;
    }

    public bool CanDownload()
    {
        return this == Ready || this == Updating || this == Relocating;
    }
}
