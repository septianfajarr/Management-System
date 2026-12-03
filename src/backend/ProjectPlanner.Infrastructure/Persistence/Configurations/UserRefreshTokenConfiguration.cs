using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Persistence.Configurations;

public sealed class UserRefreshTokenConfiguration : IEntityTypeConfiguration<UserRefreshToken>
{
    public void Configure(EntityTypeBuilder<UserRefreshToken> builder)
    {
        builder.ToTable("user_refresh_tokens", table =>
            table.HasCheckConstraint(
                "ck_user_refresh_tokens_revoked_reason",
                "revoked_reason IS NULL OR revoked_reason IN " +
                "('Logout', 'Rotated', 'ReuseDetected', 'UserDeactivated')"));

        builder.HasKey(token => token.Id);

        builder.Property(token => token.UserId).IsRequired();

        builder.Property(token => token.TokenHash)
            .IsRequired()
            .HasColumnType("char(64)");

        builder.Property(token => token.ExpiresAt).IsRequired();
        builder.Property(token => token.CreatedAt).IsRequired();
        builder.Property(token => token.RevokedAt);

        builder.Property(token => token.RevokedReason)
            .HasMaxLength(40);

        builder.Property(token => token.ReplacedByTokenHash)
            .HasColumnType("char(64)");

        builder.Property(token => token.DeviceInfo)
            .HasMaxLength(256);

        builder.Property(token => token.IpAddress)
            .HasColumnType("inet");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(token => token.TokenHash)
            .HasDatabaseName("ux_user_refresh_tokens_token_hash")
            .IsUnique();

        builder.HasIndex(token => new { token.UserId, token.ExpiresAt })
            .HasDatabaseName("ix_user_refresh_tokens_user_id_expires_at");
    }
}
