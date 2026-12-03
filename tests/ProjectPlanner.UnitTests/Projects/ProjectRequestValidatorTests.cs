using ProjectPlanner.Application.Features.Projects;
using ProjectPlanner.Contracts.Projects;

namespace ProjectPlanner.UnitTests.Projects;

public sealed class ProjectRequestValidatorTests
{
    private readonly CreateProjectRequestValidator _createValidator = new();
    private readonly UpdateProjectRequestValidator _updateValidator = new();

    [Fact]
    public void Create_WhenNameIsBlank_ShouldFail()
    {
        var result = _createValidator.Validate(new CreateProjectRequest { Name = "   " });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Create_WhenDueDateBeforeStartDate_ShouldFail()
    {
        var result = _createValidator.Validate(new CreateProjectRequest
        {
            Name = "Proyek",
            StartDate = new DateOnly(2026, 12, 31),
            DueDate = new DateOnly(2026, 12, 1),
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Create_WhenPriorityIsInvalid_ShouldFail()
    {
        var result = _createValidator.Validate(new CreateProjectRequest { Name = "Proyek", Priority = "Urgent" });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Create_WhenPayloadIsValid_ShouldPass()
    {
        var result = _createValidator.Validate(new CreateProjectRequest
        {
            Name = "Proyek",
            Description = "Deskripsi",
            StartDate = new DateOnly(2026, 12, 1),
            DueDate = new DateOnly(2026, 12, 31),
            Priority = "High",
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Update_WhenNameIsBlank_ShouldFail()
    {
        var result = _updateValidator.Validate(new UpdateProjectRequest { Name = string.Empty });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Update_WhenStatusIsInvalid_ShouldFail()
    {
        var result = _updateValidator.Validate(new UpdateProjectRequest
        {
            Name = "Proyek",
            Status = "Unknown",
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Update_WhenDueDateBeforeStartDate_ShouldFail()
    {
        var result = _updateValidator.Validate(new UpdateProjectRequest
        {
            Name = "Proyek",
            StartDate = new DateOnly(2026, 12, 31),
            DueDate = new DateOnly(2026, 12, 1),
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Update_WhenPayloadIsValid_ShouldPass()
    {
        var result = _updateValidator.Validate(new UpdateProjectRequest
        {
            Name = "Proyek",
            Priority = "Low",
            Status = "Completed",
        });

        Assert.True(result.IsValid);
    }
}
