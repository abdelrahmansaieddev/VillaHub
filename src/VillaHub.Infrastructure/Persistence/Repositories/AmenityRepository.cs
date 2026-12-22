using Microsoft.EntityFrameworkCore;
using VillaHub.Application.Interfaces;
using VillaHub.Domain.Entities;

namespace VillaHub.Infrastructure.Persistence.Repositories;

public class AmenityRepository : IAmenityRepository
{
    private readonly AppDbContext _db;

    public AmenityRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Amenity>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _db.Amenities.AsNoTracking().OrderBy(a => a.Name).ToListAsync(cancellationToken);

    public async Task<bool> AllExistAsync(IReadOnlyCollection<Guid> amenityIds, CancellationToken cancellationToken = default)
    {
        var ids = amenityIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return true;
        }

        var existingCount = await _db.Amenities.CountAsync(a => ids.Contains(a.Id), cancellationToken);
        return existingCount == ids.Count;
    }
}
