using PANiXiDA.TacticalHeroes.FileManager.Application.Folders.Write.Create;
using PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Common;

using Riok.Mapperly.Abstractions;

namespace PANiXiDA.TacticalHeroes.FileManager.Presentation.Features.Folders.Write.Create;

[Mapper]
[UseStaticMapper(typeof(FileTypeCodeMapper))]
internal static partial class CreateFolderMapper
{
    internal static partial CreateFolderCommand ToCommand(CreateFolderRequest request);

    internal static partial CreateFolderResponse ToResponse(Guid id);
}
