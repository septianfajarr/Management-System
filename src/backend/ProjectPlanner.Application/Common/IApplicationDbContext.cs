using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Domain.Entities;

namespace ProjectPlanner.Application.Common;

/// <summary>
/// Kontrak data untuk Application layer. Tidak membocorkan EF Core ke modul
/// lain selain melalui abstraksi DbSet dan SaveChanges.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Team> Teams { get; }
    DbSet<TeamMember> TeamMembers { get; }
    DbSet<Project> Projects { get; }
    DbSet<ProjectMember> ProjectMembers { get; }
    DbSet<ProjectTask> Tasks { get; }
    DbSet<TaskComment> TaskComments { get; }
    DbSet<TaskAttachment> TaskAttachments { get; }
    DbSet<ProjectActivity> ProjectActivities { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<UserRefreshToken> UserRefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    TimeProvider TimeProvider { get; }
}
