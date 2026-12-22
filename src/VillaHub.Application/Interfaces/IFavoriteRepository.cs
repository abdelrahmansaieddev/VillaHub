using VillaHub.Domain.Entities;

namespace VillaHub.Application.Interfaces;

public interface IFavoriteRepository
{
    Task<Favorite?> GetByUserAndVillaAsync(Guid userId, Guid villaId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Favorite> Items, int TotalCount)> GetByUserAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task AddAsync(Favorite favorite, CancellationToken cancellationToken = default);
    void Remove(Favorite favorite);
}
