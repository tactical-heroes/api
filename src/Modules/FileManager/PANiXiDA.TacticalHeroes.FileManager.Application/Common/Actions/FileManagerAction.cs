using System.Text.Json.Serialization;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

[JsonConverter(typeof(JsonStringEnumConverter<FileManagerAction>))]
public enum FileManagerAction
{
    CreateFolder = 1,
    UploadFile,
    Rename,
    Move,
    ChangeTypeOrOwner,
    Delete,
    Download,
    ReplaceContent
}
