using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Read.Download;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Read.Download;

[Mapper]
internal static partial class DownloadFileMapper
{
    internal static partial DownloadFileQuery ToQuery(Guid id);
}
