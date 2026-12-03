using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Application.Common;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Persistence;

public sealed class AppDbContext
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>, IApplicationDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<ProjectTask> Tasks => Set<ProjectTask>();
    public DbSet<TaskComment> TaskComments => Set<TaskComment>();
    public DbSet<TaskAttachment> TaskAttachments => Set<TaskAttachment>();
    public DbSet<ProjectActivity> ProjectActivities => Set<ProjectActivity>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<UserRefreshToken> UserRefreshTokens => Set<UserRefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // IdentityDbContext menetapkan nama tabel eksplisit (AspNetUsers, dst),
        // sehingga konvensi snake_case tidak berlaku. Nama tabel diselaraskan
        // dengan DATABASE.md.
        builder.Entity<ApplicationUser>().ToTable("asp_net_users");
        builder.Entity<ApplicationRole>().ToTable("asp_net_roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("asp_net_user_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("asp_net_user_claims");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("asp_net_role_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("asp_net_user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("asp_net_user_tokens");

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Optimistic concurrency memakai kolom sistem PostgreSQL `xmin`.
        UseXminConcurrency(builder.Entity<Team>());
        UseXminConcurrency(builder.Entity<TeamMember>());
        UseXminConcurrency(builder.Entity<Project>());
        UseXminConcurrency(builder.Entity<ProjectMember>());
        UseXminConcurrency(builder.Entity<ProjectTask>());
        UseXminConcurrency(builder.Entity<TaskComment>());
        UseXminConcurrency(builder.Entity<TaskAttachment>());
        UseXminConcurrency(builder.Entity<Notification>());
        UseXminConcurrency(builder.Entity<UserRefreshToken>());
    }

    private static void UseXminConcurrency<TEntity>(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<TEntity> builder)
        where TEntity : class
    {
        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .IsRowVersion();
    }

    public TimeProvider TimeProvider { get; } = TimeProvider.System;
}
