using VillaHub.Domain.Common;

namespace VillaHub.Domain.Entities;

public class Amenity : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public ICollection<VillaAmenity> VillaAmenities { get; set; } = new List<VillaAmenity>();
}
