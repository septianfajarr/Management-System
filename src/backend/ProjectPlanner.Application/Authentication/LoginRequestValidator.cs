using FluentValidation;
using ProjectPlanner.Contracts.Auth;

namespace ProjectPlanner.Application.Authentication;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    private const string UserIdPattern = "^[A-Za-z0-9][A-Za-z0-9._-]+$";

    public LoginRequestValidator()
    {
        RuleFor(request => request.UserId)
            .NotEmpty()
            .Matches(UserIdPattern);

        RuleFor(request => request.Email)
            .EmailAddress()
            .When(request => !string.IsNullOrWhiteSpace(request.Email));

        RuleFor(request => request.Password)
            .NotEmpty()
            .MinimumLength(8);
    }
}
