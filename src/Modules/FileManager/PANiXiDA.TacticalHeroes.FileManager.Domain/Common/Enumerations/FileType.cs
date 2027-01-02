using PANiXiDA.Core.Domain.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations;

public sealed partial class FileType : Enumeration<FileType>
{
    public const int MaxLength = 32;

    public static readonly FileType Personal = new(id: 1, name: nameof(Personal), displayName: "Личный");
    public static readonly FileType Avatar = new(id: 2, name: nameof(Avatar), displayName: "Аватар");

    private FileType(int id, string name, string displayName)
        : base(id, name)
    {
        DisplayName = displayName;
    }

    public string DisplayName { get; }

    public bool RequiresOwner => this == Personal;

    public static Result<FileType> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result.Failure<FileType>(
                Error.Validation("File type is required.")
                    .WithField(nameof(FileType)));
        }

        var normalizedValue = value.Trim();

        return TryFromName(normalizedValue, out var result) && result is not null
            ? Result.Success(result)
            : Result.Failure<FileType>(
                Error.Validation($"File type '{normalizedValue}' is invalid.")
                    .WithField(nameof(FileType)));
    }

    public static Result<FileType?> CreateOptional(string? value)
    {
        return value is null
            ? Result.Success<FileType?>(value: null)
            : Create(value).Map(type => (FileType?)type);
    }
}
