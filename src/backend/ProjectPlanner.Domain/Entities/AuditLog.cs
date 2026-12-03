using System.Net;
using ProjectPlanner.Domain.Common;

namespace ProjectPlanner.Domain.Entities;

/// <summary>
/// Audit seluruh sistem. Bersifat append-only dan hanya dibaca Administrator.
/// </summary>
public sealed class AuditLog : BaseEntity
{
    public Guid? ActorUserId { get; set; }
    public string? ActorIdentifier { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public IPAddress? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? Metadata { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
