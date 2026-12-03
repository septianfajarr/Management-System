using ProjectPlanner.Domain.Enums;

namespace ProjectPlanner.Application.Authorization;

/// <summary>
/// Aturan murni (tanpa I/O) untuk menerjemahkan role proyek menjadi capability
/// dan untuk keputusan tingkat baris seperti edit task atau hapus komentar.
/// </summary>
public static class ProjectAccessRules
{
    private static readonly IReadOnlyList<string> ManagerCapabilities = Array.AsReadOnly(new[]
    {
        ProjectCapabilities.ProjectView,
        ProjectCapabilities.ProjectEdit,
        ProjectCapabilities.ProjectArchive,
        ProjectCapabilities.MemberManage,
        ProjectCapabilities.TaskCreate,
        ProjectCapabilities.TaskUpdate,
        ProjectCapabilities.TaskAssign,
        ProjectCapabilities.TaskArchive,
        ProjectCapabilities.CommentCreate,
        ProjectCapabilities.CommentEdit,
        ProjectCapabilities.CommentDelete,
        ProjectCapabilities.AttachmentUpload,
        ProjectCapabilities.AttachmentDelete,
        ProjectCapabilities.ReportView,
        ProjectCapabilities.ActivityView,
    });

    private static readonly IReadOnlyList<string> MemberCapabilities = Array.AsReadOnly(new[]
    {
        ProjectCapabilities.ProjectView,
        ProjectCapabilities.TaskCreate,
        ProjectCapabilities.TaskUpdate,
        ProjectCapabilities.CommentCreate,
        ProjectCapabilities.CommentEdit,
        ProjectCapabilities.AttachmentUpload,
        ProjectCapabilities.AttachmentDelete,
        ProjectCapabilities.ReportView,
        ProjectCapabilities.ActivityView,
    });

    /// <summary>
    /// Administrator dan Manager mendapatkan seluruh capability proyek;
    /// Member mendapatkan subset; user tanpa akses tidak mendapat apa pun.
    /// </summary>
    public static IReadOnlyList<string> GetCapabilities(ProjectAccess access)
    {
        if (access.IsAdministrator || access.Role == ProjectRole.Manager)
        {
            return ManagerCapabilities;
        }

        return access.Role == ProjectRole.Member
            ? MemberCapabilities
            : Array.Empty<string>();
    }

    /// <summary>
    /// Member hanya boleh mengubah task yang di-assign kepadanya atau yang ia buat.
    /// </summary>
    public static bool CanEditTask(ProjectAccess access, Guid userId, Guid? assignedTo, Guid createdBy)
    {
        if (access.CanManage)
        {
            return true;
        }

        return access.Role == ProjectRole.Member
            && (assignedTo == userId || createdBy == userId);
    }

    public static bool CanAssignTask(ProjectAccess access) => access.CanManage;

    public static bool CanArchiveTask(ProjectAccess access) => access.CanManage;

    /// <summary>
    /// Komentar boleh diubah penulisnya sendiri atau Manager proyek.
    /// </summary>
    public static bool CanEditComment(ProjectAccess access, Guid userId, Guid authorId)
    {
        if (access.CanManage)
        {
            return true;
        }

        return access.IsMember && authorId == userId;
    }

    public static bool CanDeleteComment(ProjectAccess access, Guid userId, Guid authorId)
        => CanEditComment(access, userId, authorId);

    /// <summary>
    /// Attachment boleh dihapus pengunggahnya sendiri, Manager, atau Administrator.
    /// </summary>
    public static bool CanDeleteAttachment(ProjectAccess access, Guid userId, Guid uploadedBy)
    {
        if (access.CanManage)
        {
            return true;
        }

        return access.IsMember && uploadedBy == userId;
    }
}
