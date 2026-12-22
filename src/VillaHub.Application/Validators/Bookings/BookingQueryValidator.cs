using FluentValidation;
using VillaHub.Application.DTOs.Bookings;

namespace VillaHub.Application.Validators.Bookings;

public class BookingQueryValidator : AbstractValidator<BookingQuery>
{
    public BookingQueryValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().When(x => x.Status.HasValue)
            .WithMessage("Status is invalid.");

        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be 1 or more.");

        RuleFor(x => x.PageSize)
            .GreaterThanOrEqualTo(1).WithMessage("PageSize must be 1 or more.");
    }
}
