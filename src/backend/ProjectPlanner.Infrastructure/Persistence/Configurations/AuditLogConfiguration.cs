using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs", table =>
            table.HasCheckConstraint(
                "ck_audit_logs_outcome",
                "outcome IN ('Success', 'Failure')"));

        builder.HasKey(log => log.Id);

        builder.Property(log => log.ActorIdentifier)
            .HasMaxLength(256);

        builder.Property(log => log.Action)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(log => log.EntityType)
            .HasMaxLength(40);

        builder.Property(log => log.Outcome)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(log => log.IpAddress)
            .HasColumnType("inet");

        builder.Property(log => log.UserAgent)
            .HasMaxLength(512);

        builder.Property(log => log.Metadata)
            .HasColumnType("jsonb");

        builder.Property(log => log.CreatedAt).IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(log => log.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(log => log.CreatedAt)
            .HasDatabaseName("ix_audit_logs_created_at")
            .IsDescending(true);

        builder.HasIndex(log => new { log.ActorUserId, log.CreatedAt })
            .HasDatabaseName("ix_audit_logs_actor_created")
            .IsDescending(false, true);

        builder.HasIndex(log => new { log.Action, log.CreatedAt })
            .HasDatabaseName("ix_audit_logs_action_created")
            .IsDescending(false, true);
    }
}
