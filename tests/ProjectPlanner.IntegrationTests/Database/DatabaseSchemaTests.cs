using Microsoft.EntityFrameworkCore;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Domain.Enums;
using ProjectPlanner.Infrastructure.Identity;
using ProjectPlanner.Infrastructure.Persistence;
using TaskStatus = ProjectPlanner.Domain.Enums.TaskStatus;

namespace ProjectPlanner.IntegrationTests.Database;

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<PostgreSqlFixture>
{
    public const string Name = "database";
}

[Collection(DatabaseCollection.Name)]
public sealed class DatabaseSchemaTests
{
    private readonly PostgreSqlFixture _fixture;

    public DatabaseSchemaTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Migrate_WhenDatabaseEmpty_CreatesAllEighteenTables()
    {
        await using var context = _fixture.CreateContext();

        var expected = new[]
        {
            "asp_net_users",
            "asp_net_roles",
            "asp_net_user_roles",
            "asp_net_user_claims",
            "asp_net_role_claims",
            "asp_net_user_logins",
            "asp_net_user_tokens",
            "teams",
            "team_members",
            "projects",
            "project_members",
            "tasks",
            "task_comments",
            "task_attachments",
            "project_activities",
            "notifications",
            "user_refresh_tokens",
            "audit_logs",
        };

        var actual = await context.Database
            .SqlQueryRaw<string>(
                "SELECT table_name::text AS \"Value\" FROM information_schema.tables " +
                "WHERE table_schema = 'public' AND table_type = 'BASE TABLE' " +
                "AND table_name <> '__EFMigrationsHistory'")
            .ToListAsync();

        Assert.Equal(expected.OrderBy(name => name), actual.OrderBy(name => name));
    }

    [Fact]
    public async Task Task_WhenAssigneeIsNotProjectMember_IsRejectedByCompositeForeignKey()
    {
        await using var context = _fixture.CreateContext();

        var (project, owner) = await CreateProjectAsync(context, "FK assignee");
        var outsider = await CreateUserAsync(context, "outsider");

        var task = new ProjectTask
        {
            ProjectId = project.Id,
            AssignedTo = outsider.Id,
            CreatedBy = owner.Id,
            Title = "Task dengan assignee luar",
            Status = TaskStatus.ToDo,
            Priority = Priority.Medium,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };

        context.Tasks.Add(task);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());

        var postgresException = Assert.IsType<Npgsql.PostgresException>(exception.InnerException);
        Assert.Equal("23503", postgresException.SqlState);
        Assert.Equal("fk_tasks_project_members_project_id_assigned_to", postgresException.ConstraintName);
    }

    [Fact]
    public async Task Project_WhenNameIsBlank_IsRejectedByCheckConstraint()
    {
        await using var context = _fixture.CreateContext();

        var owner = await CreateUserAsync(context, "blank-project-owner");

        context.Projects.Add(new Project
        {
            Name = "   ",
            OwnerId = owner.Id,
            Status = ProjectStatus.Planning,
            Priority = Priority.Medium,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());

        var postgresException = Assert.IsType<Npgsql.PostgresException>(exception.InnerException);
        Assert.Equal("23514", postgresException.SqlState);
        Assert.Equal("ck_projects_name_not_blank", postgresException.ConstraintName);
    }

    [Fact]
    public async Task Team_WhenNameDiffersOnlyByCase_IsRejectedByUniqueIndex()
    {
        await using var context = _fixture.CreateContext();

        var now = DateTimeOffset.UtcNow;

        context.Teams.Add(new Team
        {
            Name = "Platform",
            CreatedAt = now,
            UpdatedAt = now,
        });
        await context.SaveChangesAsync();

        context.Teams.Add(new Team
        {
            Name = "platform",
            CreatedAt = now,
            UpdatedAt = now,
        });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());

        var postgresException = Assert.IsType<Npgsql.PostgresException>(exception.InnerException);
        Assert.Equal("23505", postgresException.SqlState);
        Assert.Equal("ux_teams_name", postgresException.ConstraintName);
    }

    [Fact]
    public async Task ProjectActivity_WhenUpdated_IsRejectedByAppendOnlyTrigger()
    {
        await using var context = _fixture.CreateContext();

        var (project, owner) = await CreateProjectAsync(context, "Append only");

        var activity = new ProjectActivity
        {
            ProjectId = project.Id,
            UserId = owner.Id,
            ActivityType = "project.created",
            Description = "Proyek dibuat",
            CreatedAt = DateTimeOffset.UtcNow,
        };

        context.ProjectActivities.Add(activity);
        await context.SaveChangesAsync();

        activity.Description = "Diubah";

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());

        var postgresException = Assert.IsType<Npgsql.PostgresException>(exception.InnerException);
        Assert.Equal("23001", postgresException.SqlState);
    }

    [Fact]
    public async Task Project_WhenArchived_IsHiddenByQueryFilter()
    {
        await using var context = _fixture.CreateContext();

        var (project, _) = await CreateProjectAsync(context, "Arsip");
        project.ArchivedAt = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync();

        var found = await context.Projects
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == project.Id);

        Assert.Null(found);
    }

    private static async Task<(Project Project, ApplicationUser Owner)> CreateProjectAsync(
        AppDbContext context,
        string name)
    {
        var owner = await CreateUserAsync(context, $"{name}-owner");

        var project = new Project
        {
            Name = name,
            OwnerId = owner.Id,
            Status = ProjectStatus.Planning,
            Priority = Priority.Medium,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };

        context.Projects.Add(project);
        context.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = project.Id,
            UserId = owner.Id,
            ProjectRole = ProjectRole.Manager,
            JoinedAt = DateTimeOffset.UtcNow,
        });

        await context.SaveChangesAsync();

        return (project, owner);
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        AppDbContext context,
        string label)
    {
        var suffix = Guid.CreateVersion7().ToString("N");
        var now = DateTimeOffset.UtcNow;

        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            UserName = $"{label}-{suffix}@example.com",
            NormalizedUserName = $"{label}-{suffix}@example.com".ToUpperInvariant(),
            Email = $"{label}-{suffix}@example.com",
            NormalizedEmail = $"{label}-{suffix}@example.com".ToUpperInvariant(),
            FullName = label,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
        };

        context.Users.Add(user);
        await context.SaveChangesAsync();

        return user;
    }
}
