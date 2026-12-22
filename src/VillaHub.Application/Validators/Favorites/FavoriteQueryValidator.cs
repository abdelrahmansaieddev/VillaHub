using FluentValidation;
using VillaHub.Application.DTOs.Favorites;

namespace VillaHub.Application.Validators.Favorites;

public class FavoriteQueryValidator : AbstractValidator<FavoriteQuery>
{
    public FavoriteQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be 1 or more.");

        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1).WithMessage("PageSize must be 1 or more.");
    }
}
