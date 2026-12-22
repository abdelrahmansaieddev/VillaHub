using FluentValidation;
using VillaHub.Application.DTOs.Admin;

namespace VillaHub.Application.Validators.Admin;

public class AdminUserQueryValidator : AbstractValidator<AdminUserQuery>
{
    public AdminUserQueryValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(200).When(x => x.Search is not null)
            .WithMessage("Search must not exceed 200 characters.");

        RuleFor(x => x.Role)
            .IsInEnum().When(x => x.Role.HasValue)
            .WithMessage("Role is invalid.");

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be 1 or more.");

        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1).WithMessage("PageSize must be 1 or more.");
    }
}
