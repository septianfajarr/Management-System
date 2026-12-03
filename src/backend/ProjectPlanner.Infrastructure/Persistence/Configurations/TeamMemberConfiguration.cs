using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Persistence.Configurations;

public sealed class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("team_members", table =>
            table.HasCheckConstraint(
                "ck_team_members_team_role",
                "team_role IN ('Lead', 'Member')"));

        builder.HasKey(member => new { member.TeamId, member.UserId });

        builder.Property(member => member.TeamRole)
            .HasConversion<string>()
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(member => member.JoinedAt).IsRequired();

        builder.HasOne(member => member.Team)
            .WithMany(team => team.Members)
            .HasForeignKey(member => member.TeamId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(member => member.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(member => member.UserId)
            .HasDatabaseName("ix_team_members_user_id");
    }
}
