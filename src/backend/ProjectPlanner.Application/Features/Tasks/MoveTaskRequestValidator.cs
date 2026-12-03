using FluentValidation;
using ProjectPlanner.Contracts.Tasks;

namespace ProjectPlanner.Application.Features.Tasks;

public sealed class MoveTaskRequestValidator : AbstractValidator<MoveTaskRequest>
{
    private static readonly string[] AllowedStatuses = ["ToDo", "InProgress", "Review", "Completed", "Cancelled"];

    public MoveTaskRequestValidator()
    {
        RuleFor(request => request.Status)
            .NotEmpty()
            .Must(status => AllowedStatuses.Contains(status))
            .WithMessage("Status must be one of: ToDo, InProgress, Review, Completed, Cancelled.");

        RuleFor(request => request.SortOrder)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Sort order must be greater than or equal to 0.");
    }
}
