using FluentValidation;
using VillaHub.Application.DTOs.Auth;
using VillaHub.Application.Validators.Common;

namespace VillaHub.Application.Validators.Auth;

public class VerifyOtpRequestValidator : AbstractValidator<VerifyOtpRequest>
{
    public VerifyOtpRequestValidator()
    {
        RuleFor(x => x.Email)
            .ValidEmail();

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("OTP code is required.")
            .Matches("^[0-9]{6}$").WithMessage("OTP code must be 6 digits.");
    }
}
