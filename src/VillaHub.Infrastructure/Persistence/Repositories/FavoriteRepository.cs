using Microsoft.EntityFrameworkCore;
using VillaHub.Application.Interfaces;
using VillaHub.Domain.Entities;

namespace VillaHub.Infrastructure.Persistence.Repositories;

public class FavoriteRepository : IFavoriteRepository
{
    private readonly AppDbContext _db;

    public FavoriteRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Favorite?> GetByUserAndVillaAsync(Guid userId, Guid villaId, CancellationToken cancellationToken = default) =>
        _db.Favorites
            .Include(f => f.Villa)
            .ThenInclude(v => v.Images)
            .FirstOrDefaultAsync(f => f.UserId == userId && f.VillaId == villaId, cancellationToken);

    public async Task<(IReadOnlyList<Favorite> Items, int TotalCount)> GetByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Favorites
            .AsNoTracking()
            .Include(f => f.Villa)
            .ThenInclude(v => v.Images)
            .Where(f => f.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(f => f.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(Favorite favorite, CancellationToken cancellationToken = default) =>
        await _db.Favorites.AddAsync(favorite, cancellationToken);

    public void Remove(Favorite favorite) => _db.Favorites.Remove(favorite);
}
