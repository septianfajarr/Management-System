using FluentValidation;
using ProjectPlanner.Contracts.Projects;

namespace ProjectPlanner.Application.Features.Projects;

public sealed class UpdateProjectRequestValidator : AbstractValidator<UpdateProjectRequest>
{
    private static readonly string[] AllowedStatuses = ["Planning", "Active", "OnHold", "Completed", "Cancelled"];
    private static readonly string[] AllowedPriorities = ["Low", "Medium", "High", "Critical"];

    public UpdateProjectRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(request => request.Description)
            .MaximumLength(1000)
            .When(request => request.Description is not null);

        RuleFor(request => request)
            .Must(request => request.DueDate is null || request.StartDate is null || request.DueDate >= request.StartDate)
            .WithMessage("Due date must be greater than or equal to start date.");

        RuleFor(request => request.Priority)
            .Must(priority => priority is null || AllowedPriorities.Contains(priority))
            .WithMessage("Priority must be one of: Low, Medium, High, Critical.");

        RuleFor(request => request.Status)
            .Must(status => status is null || AllowedStatuses.Contains(status))
            .WithMessage("Status must be one of: Planning, Active, OnHold, Completed, Cancelled.");
    }
}
