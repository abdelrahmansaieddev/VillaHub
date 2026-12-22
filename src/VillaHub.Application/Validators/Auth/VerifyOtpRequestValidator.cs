using FluentValidation;
using VillaHub.Application.DTOs.Auth;

namespace VillaHub.Application.Validators.Auth;

public class VerifyOtpRequestValidator : AbstractValidator<VerifyOtpRequest>
{
    public VerifyOtpRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("OTP code is required.")
            .Matches("^[0-9]{6}$").WithMessage("OTP code must be 6 digits.");
    }
}
