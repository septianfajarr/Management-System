using FluentValidation;
using ProjectPlanner.Contracts.Projects;

namespace ProjectPlanner.Application.Features.Projects;

public sealed class CreateProjectRequestValidator : AbstractValidator<CreateProjectRequest>
{
    private static readonly string[] AllowedPriorities = ["Low", "Medium", "High", "Critical"];

    public CreateProjectRequestValidator()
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
            .NotEmpty()
            .Must(priority => AllowedPriorities.Contains(priority))
            .WithMessage("Priority must be one of: Low, Medium, High, Critical.");
    }
}
