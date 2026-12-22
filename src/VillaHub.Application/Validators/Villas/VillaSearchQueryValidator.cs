using FluentValidation;
using VillaHub.Application.DTOs.Villas;

namespace VillaHub.Application.Validators.Villas;

public class VillaSearchQueryValidator : AbstractValidator<VillaSearchQuery>
{
    private static readonly string[] AllowedSortBy = { "price", "createdAt", "title", "guests" };
    private static readonly string[] AllowedDirections = { "asc", "desc" };

    public VillaSearchQueryValidator()
    {
        RuleFor(x => x.MinPrice)
            .GreaterThanOrEqualTo(0).When(x => x.MinPrice.HasValue)
            .WithMessage("Min price must be 0 or more.");

        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(0).When(x => x.MaxPrice.HasValue)
            .WithMessage("Max price must be 0 or more.");

        RuleFor(x => x)
            .Must(x => !x.MinPrice.HasValue || !x.MaxPrice.HasValue || x.MinPrice <= x.MaxPrice)
            .WithMessage("Min price must be less than or equal to max price.");

        RuleFor(x => x.Guests)
            .GreaterThan(0).When(x => x.Guests.HasValue)
            .WithMessage("Guests must be greater than 0.");

        RuleFor(x => x.SortBy)
            .Must(value => AllowedSortBy.Contains(value, StringComparer.OrdinalIgnoreCase))
            .WithMessage("SortBy must be one of: price, createdAt, title, guests.");

        RuleFor(x => x.SortDirection)
            .Must(value => AllowedDirections.Contains(value, StringComparer.OrdinalIgnoreCase))
            .WithMessage("SortDirection must be asc or desc.");

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be 1 or more.");

        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1).WithMessage("PageSize must be 1 or more.");
    }
}
