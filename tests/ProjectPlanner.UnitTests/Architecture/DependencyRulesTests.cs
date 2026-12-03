using System.Xml.Linq;

namespace ProjectPlanner.UnitTests.Architecture;

/// <summary>
/// Menegakkan arah dependency antar project dan kemurnian Contracts.
/// Aturan ini tidak boleh dilemahkan tanpa persetujuan (lihat docs/ARCHITECTURE.md).
/// </summary>
public sealed class DependencyRulesTests
{
    private static readonly string RepositoryRoot = FindRepositoryRoot();

    [Fact]
    public void Contracts_ShouldNotReferenceAnyProject()
    {
        Assert.Empty(GetProjectReferences("src/backend/ProjectPlanner.Contracts/ProjectPlanner.Contracts.csproj"));
    }

    [Fact]
    public void Contracts_ShouldOnlyAllowJsonPackages()
    {
        var allowed = new[] { "System.Text.Json" };
        var packages = GetPackageReferences("src/backend/ProjectPlanner.Contracts/ProjectPlanner.Contracts.csproj");

        Assert.All(packages, package => Assert.Contains(package, allowed));
    }

    [Fact]
    public void Domain_ShouldNotReferenceOuterLayers()
    {
        Assert.Empty(GetProjectReferences("src/backend/ProjectPlanner.Domain/ProjectPlanner.Domain.csproj"));
    }

    [Fact]
    public void Application_ShouldOnlyReferenceDomain()
    {
        var references = GetProjectReferences("src/backend/ProjectPlanner.Application/ProjectPlanner.Application.csproj");

        Assert.All(references, reference => Assert.Contains(reference, new[] { "ProjectPlanner.Domain", "ProjectPlanner.Contracts" }));
    }

    [Fact]
    public void Infrastructure_ShouldOnlyReferenceApplicationAndDomain()
    {
        var references = GetProjectReferences("src/backend/ProjectPlanner.Infrastructure/ProjectPlanner.Infrastructure.csproj");

        Assert.All(references, reference => Assert.Contains(reference, new[] { "ProjectPlanner.Application", "ProjectPlanner.Domain" }));
    }

    [Fact]
    public void Api_ShouldOnlyReferenceApplicationInfrastructureAndContracts()
    {
        var references = GetProjectReferences("src/backend/ProjectPlanner.Api/ProjectPlanner.Api.csproj");

        Assert.All(references, reference => Assert.Contains(reference, new[]
        {
            "ProjectPlanner.Application",
            "ProjectPlanner.Infrastructure",
            "ProjectPlanner.Contracts",
        }));
    }

    [Fact]
    public void Client_ShouldOnlyReferenceContracts()
    {
        var references = GetProjectReferences("src/frontend/ProjectPlanner.Client/ProjectPlanner.Client.csproj");

        Assert.All(references, reference => Assert.Equal("ProjectPlanner.Contracts", reference));
    }

    [Fact]
    public void Client_ShouldNotUseServerPackages()
    {
        var allowed = new[]
        {
            "Microsoft.AspNetCore.Components.Authorization",
            "Microsoft.AspNetCore.Components.WebAssembly",
            "Microsoft.AspNetCore.Components.WebAssembly.DevServer",
        };

        var packages = GetPackageReferences("src/frontend/ProjectPlanner.Client/ProjectPlanner.Client.csproj");

        Assert.All(packages, package => Assert.Contains(package, allowed));
    }

    [Fact]
    public void NoProject_ShouldReferenceClient()
    {
        foreach (var project in EnumerateProjectFiles())
        {
            Assert.DoesNotContain(
                GetProjectReferences(project),
                reference => reference.Equals("ProjectPlanner.Client", StringComparison.Ordinal));
        }
    }

    private static IEnumerable<string> EnumerateProjectFiles()
    {
        return Directory.EnumerateFiles(RepositoryRoot, "*.csproj", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(path => Path.GetRelativePath(RepositoryRoot, path).Replace('\\', '/'));
    }

    private static IEnumerable<string> GetProjectReferences(string relativeProjectPath)
    {
        var document = LoadProject(relativeProjectPath);
        var projectDirectory = Path.GetDirectoryName(Path.Combine(RepositoryRoot, relativeProjectPath))!;

        return document.Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => element.Attribute("Include")?.Value)
            .Where(include => !string.IsNullOrWhiteSpace(include))
            .Select(include => Path.GetFullPath(Path.Combine(projectDirectory, include!)))
            .Select(path => Path.GetFileNameWithoutExtension(path));
    }

    private static IEnumerable<string> GetPackageReferences(string relativeProjectPath)
    {
        var document = LoadProject(relativeProjectPath);

        return document.Descendants()
            .Where(element => element.Name.LocalName == "PackageReference")
            .Select(element => element.Attribute("Include")?.Value)
            .Where(include => !string.IsNullOrWhiteSpace(include))
            .Select(include => include!);
    }

    private static XDocument LoadProject(string relativeProjectPath)
    {
        var fullPath = Path.Combine(RepositoryRoot, relativeProjectPath);
        Assert.True(File.Exists(fullPath), $"Project tidak ditemukan: {fullPath}");

        return XDocument.Load(fullPath);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ProjectPlanner.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("ProjectPlanner.sln tidak ditemukan dari direktori test.");
    }
}
