namespace ProjectPlanner.Domain.Common;

/// <summary>
/// Dasar seluruh entity domain. Primary key dibuat di aplikasi memakai UUIDv7
/// agar index lebih rapat dibandingkan UUIDv4.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.CreateVersion7();
}
