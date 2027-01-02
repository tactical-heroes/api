namespace PANiXiDA.TacticalHeroes.Identity.Presentation.Features.Claims.Read.GetPermissions;

internal sealed record GetPermissionsResponse(string Type, IReadOnlyCollection<PermissionResponse> Items);

internal sealed record PermissionResponse(
    string Code,
    string DisplayName,
    string ModuleCode,
    string ModuleDisplayName,
    string ResourceCode,
    string ResourceDisplayName);
