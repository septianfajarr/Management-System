using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Persistence.Configurations;

public sealed class ProjectActivityConfiguration : IEntityTypeConfiguration<ProjectActivity>
{
    public void Configure(EntityTypeBuilder<ProjectActivity> builder)
    {
        builder.ToTable("project_activities");

        builder.HasKey(activity => activity.Id);

        builder.Property(activity => activity.ProjectId).IsRequired();
        builder.Property(activity => activity.UserId).IsRequired();

        builder.Property(activity => activity.ActivityType)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(activity => activity.EntityType)
            .HasMaxLength(40);

        builder.Property(activity => activity.EntityId);

        builder.Property(activity => activity.Metadata)
            .HasColumnType("jsonb");

        builder.Property(activity => activity.Description)
            .HasMaxLength(500);

        builder.Property(activity => activity.CreatedAt).IsRequired();

        builder.HasOne(activity => activity.Project)
            .WithMany(project => project.Activities)
            .HasForeignKey(activity => activity.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(activity => activity.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(activity => new { activity.ProjectId, activity.CreatedAt })
            .HasDatabaseName("ix_project_activities_project_id_created_at")
            .IsDescending(false, true);
    }
}
