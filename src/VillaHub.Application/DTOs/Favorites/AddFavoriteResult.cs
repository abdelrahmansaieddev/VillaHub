namespace VillaHub.Application.DTOs.Favorites;

public class AddFavoriteResult
{
    public FavoriteDto Favorite { get; set; } = null!;
    public bool AlreadyExists { get; set; }
}
