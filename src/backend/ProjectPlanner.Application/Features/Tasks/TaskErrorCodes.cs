namespace ProjectPlanner.Application.Features.Tasks;

/// <summary>
/// Kode error domain task. Pola <c>&lt;modul&gt;.&lt;alasan&gt;</c>.
/// </summary>
public static class TaskErrorCodes
{
    public const string NotFound = "task.not_found";

    public const string AssigneeNotMember = "task.assignee.not_member";

    public const string RoleInsufficient = "task.role.insufficient";

    public const string ConcurrencyConflict = "task.concurrency.conflict";
}
