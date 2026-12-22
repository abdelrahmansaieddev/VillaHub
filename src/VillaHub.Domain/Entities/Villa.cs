using VillaHub.Domain.Common;

namespace VillaHub.Domain.Entities;

public class Villa : BaseEntity
{
    public Guid OwnerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
    public int Bedrooms { get; set; }
    public int Bathrooms { get; set; }
    public int MaxGuests { get; set; }
    public bool IsActive { get; set; } = true;

    public User Owner { get; set; } = null!;
    public ICollection<VillaImage> Images { get; set; } = new List<VillaImage>();
    public ICollection<VillaAmenity> VillaAmenities { get; set; } = new List<VillaAmenity>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
}
