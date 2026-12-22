using VillaHub.Application.DTOs.Favorites;
using VillaHub.Domain.Entities;

namespace VillaHub.Application.Mappings;

public static class FavoriteMapping
{
    public static FavoriteDto ToDto(this Favorite favorite)
    {
        var villa = favorite.Villa;
        return new FavoriteDto
        {
            Id = favorite.Id,
            VillaId = favorite.VillaId,
            VillaTitle = villa?.Title ?? string.Empty,
            VillaCity = villa?.City ?? string.Empty,
            PricePerNight = villa?.PricePerNight ?? 0m,
            CoverImageUrl = villa?.Images
                .OrderByDescending(i => i.IsCover)
                .ThenBy(i => i.SortOrder)
                .ThenBy(i => i.CreatedAt)
                .Select(i => i.ImageUrl)
                .FirstOrDefault(),
            IsActive = villa?.IsActive ?? false,
            CreatedAt = favorite.CreatedAt
        };
    }
}
