using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Persistence.Configurations;

public sealed class TaskAttachmentConfiguration : IEntityTypeConfiguration<TaskAttachment>
{
    public void Configure(EntityTypeBuilder<TaskAttachment> builder)
    {
        builder.ToTable("task_attachments", table =>
            table.HasCheckConstraint(
                "ck_task_attachments_size",
                "file_size > 0 AND file_size <= 26214400"));

        builder.HasKey(attachment => attachment.Id);

        builder.Property(attachment => attachment.TaskId).IsRequired();
        builder.Property(attachment => attachment.UploadedBy).IsRequired();

        builder.Property(attachment => attachment.FileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(attachment => attachment.StorageKey)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(attachment => attachment.ContentType)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(attachment => attachment.FileSize).IsRequired();

        builder.Property(attachment => attachment.Sha256)
            .IsRequired()
            .HasColumnType("char(64)");

        builder.Property(attachment => attachment.CreatedAt).IsRequired();

        builder.HasOne<ProjectTask>()
            .WithMany()
            .HasForeignKey(attachment => attachment.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(attachment => attachment.UploadedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(attachment => attachment.StorageKey)
            .HasDatabaseName("ux_task_attachments_storage_key")
            .IsUnique();

        builder.HasIndex(attachment => attachment.TaskId)
            .HasDatabaseName("ix_task_attachments_task_id");
    }
}
