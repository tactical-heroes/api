using System.Text.Json.Serialization;

namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Users.Read.GetSelectOptions;

public sealed record UserSelectOptionResponse(
    Guid Id,
    [property: JsonPropertyName("name")] string UserName);
