using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Favorites;

namespace VillaHub.Application.Interfaces;

public interface IFavoriteService
{
    Task<Result<AddFavoriteResult>> AddAsync(Guid userId, string role, Guid villaId, CancellationToken cancellationToken = default);
    Task<Result<string>> RemoveAsync(Guid userId, string role, Guid villaId, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<FavoriteDto>>> GetMyAsync(Guid userId, string role, FavoriteQuery query, CancellationToken cancellationToken = default);
}
