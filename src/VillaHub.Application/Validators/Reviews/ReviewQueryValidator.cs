using FluentValidation;
using VillaHub.Application.DTOs.Reviews;

namespace VillaHub.Application.Validators.Reviews;

public class ReviewQueryValidator : AbstractValidator<ReviewQuery>
{
    public ReviewQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be 1 or more.");

        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1).WithMessage("PageSize must be 1 or more.");
    }
}
