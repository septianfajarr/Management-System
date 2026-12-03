using ProjectPlanner.Domain.Common;

namespace ProjectPlanner.Domain.Entities;

public sealed class TaskAttachment : BaseEntity
{
    public Guid TaskId { get; set; }
    public Guid UploadedBy { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
