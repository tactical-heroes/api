using System.ComponentModel.DataAnnotations.Schema;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.GetContents;

internal sealed record FolderHierarchyLevel(
    [property: Column("id")] Guid Id,
    [property: Column("depth")] int Depth);
