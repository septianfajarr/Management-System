using ProjectPlanner.Domain.Common;

namespace ProjectPlanner.Domain.Entities;

/// <summary>
/// Catatan aktivitas proyek. Tabel bersifat append-only; trigger database dan
/// hak akses role aplikasi mencegah UPDATE/DELETE.
/// </summary>
public sealed class ProjectActivity : BaseEntity
{
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string? Metadata { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Project Project { get; set; } = null!;
}
