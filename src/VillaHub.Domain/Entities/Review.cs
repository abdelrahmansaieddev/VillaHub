using VillaHub.Domain.Common;

namespace VillaHub.Domain.Entities;

public class Review : BaseEntity
{
    public Guid BookingId { get; set; }
    public Guid VillaId { get; set; }
    public Guid CustomerId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }

    public Booking Booking { get; set; } = null!;
    public Villa Villa { get; set; } = null!;
    public User Customer { get; set; } = null!;
}
