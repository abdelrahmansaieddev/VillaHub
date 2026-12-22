using VillaHub.Application.DTOs.Bookings;
using VillaHub.Domain.Entities;

namespace VillaHub.Application.Mappings;

public static class BookingMapping
{
    public static BookingDto ToDto(this Booking booking) => new()
    {
        Id = booking.Id,
        VillaId = booking.VillaId,
        VillaTitle = booking.Villa?.Title ?? string.Empty,
        CustomerId = booking.CustomerId,
        CustomerName = booking.Customer?.FullName ?? string.Empty,
        CheckIn = booking.CheckIn,
        CheckOut = booking.CheckOut,
        Nights = (booking.CheckOut.Date - booking.CheckIn.Date).Days,
        TotalPrice = booking.TotalPrice,
        Status = booking.Status.ToString(),
        GuestCount = booking.GuestCount,
        CreatedAt = booking.CreatedAt,
        UpdatedAt = booking.UpdatedAt
    };
}
