using ProjectPlanner.Application.Features.Tasks;
using ProjectPlanner.Contracts.Tasks;

namespace ProjectPlanner.UnitTests.Tasks;

public sealed class TaskRequestValidatorTests
{
    private readonly CreateTaskRequestValidator _createValidator = new();
    private readonly UpdateTaskRequestValidator _updateValidator = new();
    private readonly UpdateTaskStatusRequestValidator _statusValidator = new();
    private readonly MoveTaskRequestValidator _moveValidator = new();

    [Fact]
    public void Create_WhenTitleIsBlank_ShouldFail()
    {
        var result = _createValidator.Validate(new CreateTaskRequest { ProjectId = Guid.NewGuid(), Title = "   " });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Create_WhenProjectIdIsEmpty_ShouldFail()
    {
        var result = _createValidator.Validate(new CreateTaskRequest { ProjectId = Guid.Empty, Title = "Task" });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Create_WhenDueDateBeforeStartDate_ShouldFail()
    {
        var result = _createValidator.Validate(new CreateTaskRequest
        {
            ProjectId = Guid.NewGuid(),
            Title = "Task",
            StartDate = new DateOnly(2026, 12, 31),
            DueDate = new DateOnly(2026, 12, 1),
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Create_WhenPayloadIsValid_ShouldPass()
    {
        var result = _createValidator.Validate(new CreateTaskRequest
        {
            ProjectId = Guid.NewGuid(),
            Title = "Task",
            Priority = "Critical",
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Status_WhenInvalid_ShouldFail()
    {
        var result = _statusValidator.Validate(new UpdateTaskStatusRequest { Status = "Unknown" });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Status_WhenValid_ShouldPass()
    {
        var result = _statusValidator.Validate(new UpdateTaskStatusRequest { Status = "InProgress" });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Move_WhenSortOrderNegative_ShouldFail()
    {
        var result = _moveValidator.Validate(new MoveTaskRequest { Status = "Review", SortOrder = -1 });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Update_WhenStatusInvalid_ShouldFail()
    {
        var result = _updateValidator.Validate(new UpdateTaskRequest { Title = "Task", Status = "Unknown" });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Update_WhenValid_ShouldPass()
    {
        var result = _updateValidator.Validate(new UpdateTaskRequest { Title = "Task", Status = "Completed" });

        Assert.True(result.IsValid);
    }
}
