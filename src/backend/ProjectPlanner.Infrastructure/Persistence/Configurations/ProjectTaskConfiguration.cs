using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Persistence.Configurations;

public sealed class ProjectTaskConfiguration : IEntityTypeConfiguration<ProjectTask>
{
    public void Configure(EntityTypeBuilder<ProjectTask> builder)
    {
        builder.ToTable("tasks", table =>
        {
            table.HasCheckConstraint("ck_tasks_title_not_blank", "length(btrim(title)) > 0");
            table.HasCheckConstraint(
                "ck_tasks_date_range",
                "due_date IS NULL OR start_date IS NULL OR due_date >= start_date");
            table.HasCheckConstraint(
                "ck_tasks_completed_at",
                "status <> 'Completed' OR completed_at IS NOT NULL");
            table.HasCheckConstraint(
                "ck_tasks_status",
                "status IN ('ToDo', 'InProgress', 'Review', 'Completed', 'Cancelled')");
            table.HasCheckConstraint(
                "ck_tasks_priority",
                "priority IN ('Low', 'Medium', 'High', 'Critical')");
        });

        builder.HasKey(task => task.Id);

        builder.Property(task => task.ProjectId).IsRequired();
        builder.Property(task => task.AssignedTo);
        builder.Property(task => task.CreatedBy).IsRequired();

        builder.Property(task => task.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(task => task.Description);

        builder.Property(task => task.Status)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(task => task.Priority)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(task => task.SortOrder)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(task => task.StartDate);
        builder.Property(task => task.DueDate);
        builder.Property(task => task.CompletedAt);
        builder.Property(task => task.CreatedAt).IsRequired();
        builder.Property(task => task.UpdatedAt).IsRequired();
        builder.Property(task => task.ArchivedAt);

        builder.HasOne(task => task.Project)
            .WithMany(project => project.Tasks)
            .HasForeignKey(task => task.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(task => task.AssignedTo)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ProjectMember>()
            .WithMany()
            .HasForeignKey(task => new { task.ProjectId, task.AssignedTo })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(task => task.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(task => task.ArchivedAt == null);

        builder.HasIndex(task => new { task.ProjectId, task.Status, task.SortOrder })
            .HasDatabaseName("ix_tasks_project_status_sort")
            .HasFilter("archived_at IS NULL");

        builder.HasIndex(task => new { task.ProjectId, task.AssignedTo })
            .HasDatabaseName("ix_tasks_project_assigned");

        builder.HasIndex(task => new { task.AssignedTo, task.Status })
            .HasDatabaseName("ix_tasks_assigned_status")
            .HasFilter("archived_at IS NULL");

        builder.HasIndex(task => task.DueDate)
            .HasDatabaseName("ix_tasks_due_date")
            .HasFilter("archived_at IS NULL");
    }
}
