using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

internal static class FileTypeCodeMapper
{
    internal static FileType ToFileType(string? code)
    {
        var normalized = code?.Trim();
        return Enum.TryParse<FileType>(value: normalized, ignoreCase: true, result: out var type)
            && string.Equals(a: Enum.GetName(type), b: normalized, comparisonType: StringComparison.OrdinalIgnoreCase)
            ? type
            : default;
    }

    internal static FileType? ToOptionalFileType(string? code)
    {
        return code is null ? null : ToFileType(code);
    }
}
