using PANiXiDA.TacticalHeroes.FileManager.Application.Enumerations;
using PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Folders.Read.DbModels;

namespace PANiXiDA.TacticalHeroes.FileManager.Infrastructure.Persistence.Features.Files.Read.DbModels;

public sealed class FileReadDbModel : AuditableReadDbModel<Guid>
{
    public string Name { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public FileType Type { get; set; }
    public Guid? UserId { get; set; }
    public Guid? FolderId { get; set; }
    public FileStatus Status { get; set; }
    public string? ContentType { get; set; }
    public long? Size { get; set; }
    public string? VersionId { get; set; }
    public Guid? OperationAttemptId { get; set; }

    public FolderReadDbModel? Folder { get; set; }
}
