using VillaHub.Domain.Common;
using VillaHub.Domain.Enums;

namespace VillaHub.Domain.Entities;

public class Booking : BaseEntity
{
    public Guid VillaId { get; set; }
    public Guid CustomerId { get; set; }
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public decimal TotalPrice { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public int GuestCount { get; set; }

    public Villa Villa { get; set; } = null!;
    public User Customer { get; set; } = null!;
    public Review? Review { get; set; }
}
