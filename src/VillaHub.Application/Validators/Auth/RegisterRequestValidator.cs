using FluentValidation;
using VillaHub.Application.DTOs.Auth;
using VillaHub.Application.Validators.Common;

namespace VillaHub.Application.Validators.Auth;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName)
            .ValidFullName();

        RuleFor(x => x.Email)
            .ValidEmail();

        RuleFor(x => x.Password)
            .StrongPassword();

        When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber), () =>
        {
            RuleFor(x => x.PhoneNumber!)
                .MaximumLength(30).WithMessage("Phone number must not exceed 30 characters.")
                .Matches(ValidationRules.PhonePattern)
                .WithMessage("Phone number format is invalid. Use digits, spaces, +, -, or parentheses (7-20 characters).");
        });

        RuleFor(x => x.Role)
            .NotEmpty().WithMessage("Role is required.")
            .Must(role => role.Equals("Customer", StringComparison.OrdinalIgnoreCase)
                          || role.Equals("Owner", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Role must be Customer or Owner.");
    }
}
