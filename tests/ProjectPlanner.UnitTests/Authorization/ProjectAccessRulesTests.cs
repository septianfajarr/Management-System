using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Domain.Enums;

namespace ProjectPlanner.UnitTests.Authorization;

public sealed class ProjectAccessRulesTests
{
    private static readonly Guid ProjectId = Guid.CreateVersion7();
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid OtherUserId = Guid.CreateVersion7();

    [Fact]
    public void GetCapabilities_ForAdministrator_ReturnsAllProjectCapabilities()
    {
        var access = new ProjectAccess(ProjectId, Role: null, IsAdministrator: true);

        var capabilities = ProjectAccessRules.GetCapabilities(access);

        Assert.Contains(ProjectCapabilities.ProjectEdit, capabilities);
        Assert.Contains(ProjectCapabilities.MemberManage, capabilities);
        Assert.Contains(ProjectCapabilities.TaskAssign, capabilities);
        Assert.Contains(ProjectCapabilities.TaskArchive, capabilities);
        Assert.Contains(ProjectCapabilities.AttachmentDelete, capabilities);
    }

    [Fact]
    public void GetCapabilities_ForProjectManager_MatchesAdministratorCapabilities()
    {
        var administrator = new ProjectAccess(ProjectId, Role: null, IsAdministrator: true);
        var manager = new ProjectAccess(ProjectId, ProjectRole.Manager, IsAdministrator: false);

        Assert.Equal(
            ProjectAccessRules.GetCapabilities(administrator),
            ProjectAccessRules.GetCapabilities(manager));
    }

    [Fact]
    public void GetCapabilities_ForMember_ExcludesManagementCapabilities()
    {
        var access = new ProjectAccess(ProjectId, ProjectRole.Member, IsAdministrator: false);

        var capabilities = ProjectAccessRules.GetCapabilities(access);

        Assert.Contains(ProjectCapabilities.ProjectView, capabilities);
        Assert.Contains(ProjectCapabilities.TaskCreate, capabilities);
        Assert.Contains(ProjectCapabilities.CommentCreate, capabilities);
        Assert.Contains(ProjectCapabilities.ReportView, capabilities);
        Assert.DoesNotContain(ProjectCapabilities.ProjectEdit, capabilities);
        Assert.DoesNotContain(ProjectCapabilities.MemberManage, capabilities);
        Assert.DoesNotContain(ProjectCapabilities.TaskAssign, capabilities);
        Assert.DoesNotContain(ProjectCapabilities.TaskArchive, capabilities);
    }

    [Fact]
    public void GetCapabilities_ForNonMember_ReturnsEmpty()
    {
        var access = ProjectAccess.None(ProjectId);

        Assert.Empty(ProjectAccessRules.GetCapabilities(access));
        Assert.False(access.CanView);
        Assert.False(access.CanManage);
    }

    [Fact]
    public void CanEditTask_ForMember_OnlyWhenAssigneeOrCreator()
    {
        var access = new ProjectAccess(ProjectId, ProjectRole.Member, IsAdministrator: false);

        Assert.True(ProjectAccessRules.CanEditTask(access, UserId, assignedTo: UserId, createdBy: OtherUserId));
        Assert.True(ProjectAccessRules.CanEditTask(access, UserId, assignedTo: OtherUserId, createdBy: UserId));
        Assert.False(ProjectAccessRules.CanEditTask(access, UserId, assignedTo: OtherUserId, createdBy: OtherUserId));
        Assert.False(ProjectAccessRules.CanEditTask(access, UserId, assignedTo: null, createdBy: OtherUserId));
    }

    [Fact]
    public void CanEditTask_ForManagerOrAdministrator_AlwaysTrue()
    {
        var manager = new ProjectAccess(ProjectId, ProjectRole.Manager, IsAdministrator: false);
        var administrator = new ProjectAccess(ProjectId, Role: null, IsAdministrator: true);

        Assert.True(ProjectAccessRules.CanEditTask(manager, UserId, assignedTo: OtherUserId, createdBy: OtherUserId));
        Assert.True(ProjectAccessRules.CanEditTask(administrator, UserId, assignedTo: OtherUserId, createdBy: OtherUserId));
    }

    [Fact]
    public void CanEditComment_ForMember_OnlyOwnComment()
    {
        var access = new ProjectAccess(ProjectId, ProjectRole.Member, IsAdministrator: false);

        Assert.True(ProjectAccessRules.CanEditComment(access, UserId, authorId: UserId));
        Assert.False(ProjectAccessRules.CanEditComment(access, UserId, authorId: OtherUserId));
        Assert.False(ProjectAccessRules.CanDeleteComment(access, UserId, authorId: OtherUserId));
    }

    [Fact]
    public void CanDeleteAttachment_ForMember_OnlyOwnUpload()
    {
        var access = new ProjectAccess(ProjectId, ProjectRole.Member, IsAdministrator: false);
        var manager = new ProjectAccess(ProjectId, ProjectRole.Manager, IsAdministrator: false);

        Assert.True(ProjectAccessRules.CanDeleteAttachment(access, UserId, uploadedBy: UserId));
        Assert.False(ProjectAccessRules.CanDeleteAttachment(access, UserId, uploadedBy: OtherUserId));
        Assert.True(ProjectAccessRules.CanDeleteAttachment(manager, UserId, uploadedBy: OtherUserId));
    }

    [Fact]
    public void TaskAssignmentAndArchival_RequireManagementAccess()
    {
        var member = new ProjectAccess(ProjectId, ProjectRole.Member, IsAdministrator: false);
        var manager = new ProjectAccess(ProjectId, ProjectRole.Manager, IsAdministrator: false);

        Assert.False(ProjectAccessRules.CanAssignTask(member));
        Assert.False(ProjectAccessRules.CanArchiveTask(member));
        Assert.True(ProjectAccessRules.CanAssignTask(manager));
        Assert.True(ProjectAccessRules.CanArchiveTask(manager));
    }
}
