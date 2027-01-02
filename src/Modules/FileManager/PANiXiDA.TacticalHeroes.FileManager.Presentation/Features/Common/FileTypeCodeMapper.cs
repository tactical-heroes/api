using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

internal static class FileTypeCodeMapper
{
    internal static FileType ToFileType(string code)
    {
        return Enum.TryParse<FileType>(code, out var type) ? type : default;
    }
}
