using FluentValidation;
using ProjectPlanner.Contracts.Teams;

namespace ProjectPlanner.Application.Features.Teams;

public sealed class CreateTeamRequestValidator : AbstractValidator<CreateTeamRequest>
{
    public CreateTeamRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Description).MaximumLength(500).When(request => request.Description is not null);
    }
}

public sealed class UpdateTeamRequestValidator : AbstractValidator<UpdateTeamRequest>
{
    public UpdateTeamRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Description).MaximumLength(500).When(request => request.Description is not null);
    }
}

public sealed class AddTeamMemberRequestValidator : AbstractValidator<AddTeamMemberRequest>
{
    public AddTeamMemberRequestValidator()
    {
        RuleFor(request => request.UserId).NotEmpty();
        RuleFor(request => request.TeamRole)
            .NotEmpty()
            .Must(role => role.Equals("Lead", StringComparison.OrdinalIgnoreCase) || role.Equals("Member", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Team role must be Lead or Member.");
    }
}
