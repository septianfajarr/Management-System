using ProjectPlanner.Application.Authorization;
using ProjectPlanner.Infrastructure.Identity;

namespace ProjectPlanner.UnitTests.Authorization;

public sealed class PermissionMatrixTests
{
    [Fact]
    public void Roles_ContainsExactlyTheThreeGlobalRoles()
    {
        Assert.Equal(
            GlobalRoles.All.OrderBy(role => role, StringComparer.Ordinal),
            PermissionMatrix.Roles.Keys.OrderBy(role => role, StringComparer.Ordinal));
    }

    [Fact]
    public void Administrator_HasEveryDefinedPermission()
    {
        var permissions = PermissionMatrix.Roles[GlobalRoles.Administrator];

        Assert.Equal(
            Permissions.All.OrderBy(permission => permission, StringComparer.Ordinal),
            permissions.OrderBy(permission => permission, StringComparer.Ordinal));
    }

    [Fact]
    public void ProjectManager_HasProjectCreateTeamManageAndReportView()
    {
        var permissions = PermissionMatrix.Roles[GlobalRoles.ProjectManager];

        Assert.Equal(
            new[] { Permissions.ProjectCreate, Permissions.ReportView, Permissions.TeamManage },
            permissions.OrderBy(permission => permission, StringComparer.Ordinal));
    }

    [Fact]
    public void Member_OnlyHasReportView()
    {
        var permissions = PermissionMatrix.Roles[GlobalRoles.Member];

        Assert.Equal(new[] { Permissions.ReportView }, permissions);
    }

    [Fact]
    public void EveryRolePermission_IsADefinedPermission()
    {
        var defined = Permissions.All.ToHashSet(StringComparer.Ordinal);

        foreach (var (role, permissions) in PermissionMatrix.Roles)
        {
            Assert.All(
                permissions,
                permission => Assert.True(
                    defined.Contains(permission),
                    $"Permission '{permission}' pada role '{role}' tidak terdaftar di Permissions."));
        }
    }
}
