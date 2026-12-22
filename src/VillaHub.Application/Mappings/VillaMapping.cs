using VillaHub.Application.DTOs.Amenities;
using VillaHub.Application.DTOs.Villas;
using VillaHub.Domain.Entities;

namespace VillaHub.Application.Mappings;

public static class VillaMapping
{
    public static VillaDto ToDto(this Villa villa) => new()
    {
        Id = villa.Id,
        OwnerId = villa.OwnerId,
        Title = villa.Title,
        Description = villa.Description,
        Address = villa.Address,
        City = villa.City,
        PricePerNight = villa.PricePerNight,
        Bedrooms = villa.Bedrooms,
        Bathrooms = villa.Bathrooms,
        MaxGuests = villa.MaxGuests,
        IsActive = villa.IsActive,
        CreatedAt = villa.CreatedAt,
        UpdatedAt = villa.UpdatedAt,
        Images = villa.Images
            .OrderByDescending(i => i.IsCover)
            .ThenBy(i => i.SortOrder)
            .ThenBy(i => i.CreatedAt)
            .Select(i => i.ToDto())
            .ToList(),
        Amenities = villa.VillaAmenities
            .Where(va => va.Amenity is not null)
            .Select(va => new AmenityDto { Id = va.Amenity.Id, Name = va.Amenity.Name })
            .OrderBy(a => a.Name)
            .ToList()
    };

    public static VillaImageDto ToDto(this VillaImage image) => new()
    {
        Id = image.Id,
        ImageUrl = image.ImageUrl,
        IsCover = image.IsCover,
        SortOrder = image.SortOrder
    };
}
