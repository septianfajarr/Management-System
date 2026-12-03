using FluentValidation;
using ProjectPlanner.Contracts.Tasks;

namespace ProjectPlanner.Application.Features.Tasks;

public sealed class UpdateTaskStatusRequestValidator : AbstractValidator<UpdateTaskStatusRequest>
{
    private static readonly string[] AllowedStatuses = ["ToDo", "InProgress", "Review", "Completed", "Cancelled"];

    public UpdateTaskStatusRequestValidator()
    {
        RuleFor(request => request.Status)
            .NotEmpty()
            .Must(status => AllowedStatuses.Contains(status))
            .WithMessage("Status must be one of: ToDo, InProgress, Review, Completed, Cancelled.");
    }
}
