using VillaHub.Domain.Common;

namespace VillaHub.Domain.Entities;

public class VillaAmenity : BaseEntity
{
    public Guid VillaId { get; set; }
    public Guid AmenityId { get; set; }

    public Villa Villa { get; set; } = null!;
    public Amenity Amenity { get; set; } = null!;
}
