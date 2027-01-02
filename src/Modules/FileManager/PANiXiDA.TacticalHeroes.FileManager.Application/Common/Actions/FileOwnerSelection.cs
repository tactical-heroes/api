using System.Text.Json.Serialization;

namespace PANiXiDA.TacticalHeroes.FileManager.Application.Common.Actions;

[JsonConverter(typeof(JsonStringEnumConverter<FileOwnerSelection>))]
public enum FileOwnerSelection
{
    None,
    CurrentUser,
    AnyAllowedUser,
    Fixed
}
