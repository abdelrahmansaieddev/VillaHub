namespace VillaHub.Application.DTOs.Bookings;

public class CreateBookingRequest
{
    public Guid VillaId { get; set; }
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public int GuestCount { get; set; }
}
