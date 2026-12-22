namespace VillaHub.Application.DTOs.Favorites;

public class FavoriteDto
{
    public Guid Id { get; set; }
    public Guid VillaId { get; set; }
    public string VillaTitle { get; set; } = string.Empty;
    public string VillaCity { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
    public string? CoverImageUrl { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
