using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.Infrastructure.Persistence.Configurations;

public sealed class TaskCommentConfiguration : IEntityTypeConfiguration<TaskComment>
{
    public void Configure(EntityTypeBuilder<TaskComment> builder)
    {
        builder.ToTable("task_comments", table =>
            table.HasCheckConstraint(
                "ck_task_comments_content_not_blank",
                "length(btrim(content)) > 0"));

        builder.HasKey(comment => comment.Id);

        builder.Property(comment => comment.TaskId).IsRequired();
        builder.Property(comment => comment.UserId).IsRequired();

        builder.Property(comment => comment.Content)
            .IsRequired();

        builder.Property(comment => comment.CreatedAt).IsRequired();
        builder.Property(comment => comment.UpdatedAt).IsRequired();
        builder.Property(comment => comment.ArchivedAt);

        builder.HasOne(comment => comment.Task)
            .WithMany(task => task.Comments)
            .HasForeignKey(comment => comment.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(comment => comment.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(comment => comment.ArchivedAt == null);

        builder.HasIndex(comment => new { comment.TaskId, comment.CreatedAt })
            .HasDatabaseName("ix_task_comments_task_id_created_at");
    }
}
