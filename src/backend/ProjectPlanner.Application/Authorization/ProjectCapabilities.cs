namespace ProjectPlanner.Application.Authorization;

/// <summary>
/// Capability di dalam satu proyek. Dipakai frontend untuk menampilkan atau
/// menyembunyikan aksi; API tetap menolak permintaan tanpa hak yang sesuai.
/// </summary>
public static class ProjectCapabilities
{
    public const string ProjectView = "project.view";

    public const string ProjectEdit = "project.edit";

    public const string ProjectArchive = "project.archive";

    public const string MemberManage = "member.manage";

    public const string TaskCreate = "task.create";

    public const string TaskUpdate = "task.update";

    public const string TaskAssign = "task.assign";

    public const string TaskArchive = "task.archive";

    public const string CommentCreate = "comment.create";

    public const string CommentEdit = "comment.edit";

    public const string CommentDelete = "comment.delete";

    public const string AttachmentUpload = "attachment.upload";

    public const string AttachmentDelete = "attachment.delete";

    public const string ReportView = "report.view";

    public const string ActivityView = "activity.view";
}
