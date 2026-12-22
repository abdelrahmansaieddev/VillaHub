using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Favorites;
using VillaHub.Application.Interfaces;

namespace VillaHub.API.Controllers;

[Authorize(Policy = "CustomerOnly")]
[Route("api/[controller]")]
public class FavoritesController : ApiControllerBase
{
    private readonly IFavoriteService _favoriteService;

    public FavoritesController(IFavoriteService favoriteService)
    {
        _favoriteService = favoriteService;
    }

    [HttpPost("{villaId:guid}")]
    public async Task<IActionResult> Add(Guid villaId, CancellationToken cancellationToken)
    {
        var result = await _favoriteService.AddAsync(CurrentUserId, CurrentUserRole, villaId, cancellationToken);
        if (result.IsSuccess)
        {
            var response = ApiResponse<FavoriteDto>.Ok(result.Data!.Favorite, result.Message);
            return result.Data.AlreadyExists
                ? Ok(response)
                : StatusCode(StatusCodes.Status201Created, response);
        }

        return FromResult(result);
    }

    [HttpDelete("{villaId:guid}")]
    public async Task<IActionResult> Remove(Guid villaId, CancellationToken cancellationToken)
    {
        var result = await _favoriteService.RemoveAsync(CurrentUserId, CurrentUserRole, villaId, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMy([FromQuery] FavoriteQuery query, CancellationToken cancellationToken)
    {
        var result = await _favoriteService.GetMyAsync(CurrentUserId, CurrentUserRole, query, cancellationToken);
        return FromResult(result);
    }
}
