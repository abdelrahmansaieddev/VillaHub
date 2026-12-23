using FluentValidation;
using VillaHub.Application.DTOs.Auth;
using VillaHub.Application.Validators.Common;

namespace VillaHub.Application.Validators.Auth;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .ValidEmail();

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}
