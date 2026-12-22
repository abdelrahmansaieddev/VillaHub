using FluentValidation;
using VillaHub.Application.DTOs.Bookings;

namespace VillaHub.Application.Validators.Bookings;

public class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingRequestValidator()
    {
        RuleFor(x => x.VillaId)
            .NotEmpty().WithMessage("Villa id is required.");

        RuleFor(x => x.CheckIn)
            .NotEmpty().WithMessage("Check-in date is required.")
            .Must(value => value > DateTime.UtcNow).WithMessage("Check-in date must be in the future.");

        RuleFor(x => x.CheckOut)
            .NotEmpty().WithMessage("Check-out date is required.")
            .Must((request, value) => value.Date > request.CheckIn.Date)
            .WithMessage("Check-out date must be after check-in date.");

        RuleFor(x => x.GuestCount)
            .GreaterThan(0).WithMessage("Guest count must be greater than 0.");
    }
}
