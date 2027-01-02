using PANiXiDA.TacticalHeroes.FileManager.Application.Files.Write.Update;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Files.Write.Update;

[Mapper]
[UseStaticMapper(typeof(FileTypeCodeMapper))]
internal static partial class UpdateFileMapper
{
    internal static partial UpdateFileCommand ToCommand(UpdateFileRequest request, Guid id);
}
