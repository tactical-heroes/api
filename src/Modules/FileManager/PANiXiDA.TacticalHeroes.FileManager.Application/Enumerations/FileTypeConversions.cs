using DomainFileType = PANiXiDA.TacticalHeroes.FileManager.Domain.Common.Enumerations.FileType;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

internal static class FileTypeConversions
{
    public static Result<DomainFileType> ToDomainResult(this FileType value)
    {
        return Enum.IsDefined(value)
            ? Result.Success(value.ToDomain())
            : Result.Failure<DomainFileType>(
                Error.Validation($"File type '{value}' is invalid.")
                    .WithField(nameof(FileType)));
    }
}
