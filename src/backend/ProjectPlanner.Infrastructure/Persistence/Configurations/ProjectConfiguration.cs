using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Persistence.Configurations;

public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("projects", table =>
        {
            table.HasCheckConstraint("ck_projects_name_not_blank", "length(btrim(name)) > 0");
            table.HasCheckConstraint(
                "ck_projects_date_range",
                "due_date IS NULL OR start_date IS NULL OR due_date >= start_date");
            table.HasCheckConstraint(
                "ck_projects_status",
                "status IN ('Planning', 'Active', 'OnHold', 'Completed', 'Cancelled')");
            table.HasCheckConstraint(
                "ck_projects_priority",
                "priority IN ('Low', 'Medium', 'High', 'Critical')");
        });

        builder.HasKey(project => project.Id);

        builder.Property(project => project.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(project => project.Description);

        builder.Property(project => project.OwnerId).IsRequired();

        builder.Property(project => project.StartDate);
        builder.Property(project => project.DueDate);

        builder.Property(project => project.Status)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(project => project.Priority)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(project => project.CreatedAt).IsRequired();
        builder.Property(project => project.UpdatedAt).IsRequired();
        builder.Property(project => project.ArchivedAt);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(project => project.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(project => project.ArchivedAt == null);

        builder.HasIndex(project => project.OwnerId)
            .HasDatabaseName("ix_projects_owner_id");

        builder.HasIndex(project => project.Status)
            .HasDatabaseName("ix_projects_status");

        builder.HasIndex(project => project.DueDate)
            .HasDatabaseName("ix_projects_due_date");

        builder.HasIndex(project => new { project.Status, project.DueDate })
            .HasDatabaseName("ix_projects_active")
            .HasFilter("archived_at IS NULL");
    }
}
