using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications", table =>
        {
            table.HasCheckConstraint(
                "ck_notifications_title_not_blank",
                "length(btrim(title)) > 0");
            table.HasCheckConstraint(
                "ck_notifications_read_at",
                "read_at IS NULL OR read_at >= created_at");
        });

        builder.HasKey(notification => notification.Id);

        builder.Property(notification => notification.UserId).IsRequired();

        builder.Property(notification => notification.Type)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(notification => notification.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(notification => notification.Message)
            .IsRequired();

        builder.Property(notification => notification.TargetUrl)
            .HasMaxLength(500);

        builder.Property(notification => notification.CreatedAt).IsRequired();
        builder.Property(notification => notification.ReadAt);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(notification => notification.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(notification => notification.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<ProjectTask>()
            .WithMany()
            .HasForeignKey(notification => notification.TaskId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(notification => new { notification.UserId, notification.CreatedAt })
            .HasDatabaseName("ix_notifications_user_created")
            .IsDescending(false, true);

        builder.HasIndex(notification => new { notification.UserId, notification.CreatedAt })
            .HasDatabaseName("ix_notifications_unread")
            .HasFilter("read_at IS NULL")
            .IsDescending(false, true);
    }
}
