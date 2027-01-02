using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Write.Update;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Write.Update;

[Mapper]
[UseStaticMapper(typeof(FileTypeCodeMapper))]
internal static partial class UpdateFolderMapper
{
    internal static partial UpdateFolderCommand ToCommand(UpdateFolderRequest request, Guid id);
}
