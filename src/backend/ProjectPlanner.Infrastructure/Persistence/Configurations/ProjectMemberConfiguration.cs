using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Persistence.Configurations;

public sealed class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
{
    public void Configure(EntityTypeBuilder<ProjectMember> builder)
    {
        builder.ToTable("project_members", table =>
            table.HasCheckConstraint(
                "ck_project_members_project_role",
                "project_role IN ('Manager', 'Member')"));

        builder.HasKey(member => new { member.ProjectId, member.UserId });

        builder.Property(member => member.ProjectRole)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(member => member.JoinedAt).IsRequired();

        builder.HasOne(member => member.Project)
            .WithMany(project => project.Members)
            .HasForeignKey(member => member.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(member => member.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(member => member.UserId)
            .HasDatabaseName("ix_project_members_user_id");
    }
}
