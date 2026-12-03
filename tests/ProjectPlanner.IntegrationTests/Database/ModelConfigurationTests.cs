using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using ProjectPlanner.Domain.Entities;
using ProjectPlanner.Infrastructure.Persistence;

namespace ProjectPlanner.IntegrationTests.Database;

/// <summary>
/// Memeriksa model EF tanpa membuka koneksi database. Test ini tetap berjalan
/// walau Docker belum tersedia.
/// </summary>
public sealed class ModelConfigurationTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=projectplanner_model;Username=postgres")
            .UseSnakeCaseNamingConvention()
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public void Model_ContainsExactlyEighteenTables()
    {
        using var context = CreateContext();

        var tableNames = context.Model.GetEntityTypes()
            .Select(entity => entity.GetTableName())
            .Where(name => name is not null)
            .Distinct()
            .OrderBy(name => name)
            .ToList();

        Assert.Equal(18, tableNames.Count);
        Assert.Contains("asp_net_users", tableNames);
        Assert.Contains("asp_net_roles", tableNames);
        Assert.Contains("tasks", tableNames);
        Assert.Contains("project_members", tableNames);
        Assert.Contains("user_refresh_tokens", tableNames);
        Assert.Contains("audit_logs", tableNames);
    }

    [Fact]
    public void ProjectTask_MapsToTasksTableAndHasCompositeAssigneeForeignKey()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(typeof(ProjectTask));

        Assert.NotNull(entity);
        Assert.Equal("tasks", entity.GetTableName());

        var compositeForeignKey = entity.GetForeignKeys()
            .Single(foreignKey => foreignKey.Properties.Count == 2);

        Assert.Equal(
            new[] { nameof(ProjectTask.ProjectId), nameof(ProjectTask.AssignedTo) },
            compositeForeignKey.Properties.Select(property => property.Name));
        Assert.Equal("project_members", compositeForeignKey.PrincipalEntityType.GetTableName());
        Assert.Equal(DeleteBehavior.Restrict, compositeForeignKey.DeleteBehavior);
    }

    [Fact]
    public void Project_UsesXminAsConcurrencyToken()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(typeof(Project));

        Assert.NotNull(entity);

        var xmin = entity.FindProperty("xmin");

        Assert.NotNull(xmin);
        Assert.True(xmin.IsConcurrencyToken);
        Assert.Equal("xmin", xmin.GetColumnName());
        Assert.Equal(ValueGenerated.OnAddOrUpdate, xmin.ValueGenerated);
    }
}
