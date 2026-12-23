using FluentValidation;
using VillaHub.Application.DTOs.Users;
using VillaHub.Application.Validators.Common;

namespace VillaHub.Application.Validators.Users;

public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.FullName)
            .ValidFullName();

        When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber), () =>
        {
            RuleFor(x => x.PhoneNumber!)
                .MaximumLength(30).WithMessage("Phone number must not exceed 30 characters.")
                .Matches(ValidationRules.PhonePattern)
                .WithMessage("Phone number format is invalid. Use digits, spaces, +, -, or parentheses (7-20 characters).");
        });
    }
}
