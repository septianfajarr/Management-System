using FluentValidation;
using ProjectPlanner.Contracts.ProjectMembers;

namespace ProjectPlanner.Application.Features.ProjectMembers;

public sealed class AddProjectMemberRequestValidator : AbstractValidator<AddProjectMemberRequest>
{
    public AddProjectMemberRequestValidator()
    {
        RuleFor(request => request.UserId).NotEmpty();
        RuleFor(request => request.ProjectRole)
            .NotEmpty()
            .Must(role => role.Equals("Manager", StringComparison.OrdinalIgnoreCase) || role.Equals("Member", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Project role must be Manager or Member.");
    }
}

public sealed class UpdateProjectMemberRoleRequestValidator : AbstractValidator<UpdateProjectMemberRoleRequest>
{
    public UpdateProjectMemberRoleRequestValidator()
    {
        RuleFor(request => request.ProjectRole)
            .NotEmpty()
            .Must(role => role.Equals("Manager", StringComparison.OrdinalIgnoreCase) || role.Equals("Member", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Project role must be Manager or Member.");
    }
}
