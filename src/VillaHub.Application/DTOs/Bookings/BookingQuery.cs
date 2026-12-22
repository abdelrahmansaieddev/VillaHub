using VillaHub.Domain.Enums;

namespace VillaHub.Application.DTOs.Bookings;

public class BookingQuery
{
    public BookingStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
