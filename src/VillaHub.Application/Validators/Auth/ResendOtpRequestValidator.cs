using FluentValidation;
using VillaHub.Application.DTOs.Auth;
using VillaHub.Application.Validators.Common;

namespace VillaHub.Application.Validators.Auth;

public class ResendOtpRequestValidator : AbstractValidator<ResendOtpRequest>
{
    public ResendOtpRequestValidator()
    {
        RuleFor(x => x.Email)
            .ValidEmail();
    }
}
