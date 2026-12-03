using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectPlanner.Domain.Entities;

namespace ProjectPlanner.Infrastructure.Persistence.Configurations;

public sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("teams");

        builder.HasKey(team => team.Id);

        builder.Property(team => team.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(team => team.Description);

        builder.Property(team => team.CreatedAt).IsRequired();
        builder.Property(team => team.UpdatedAt).IsRequired();
        builder.Property(team => team.ArchivedAt);

        builder.HasQueryFilter(team => team.ArchivedAt == null);
    }
}
