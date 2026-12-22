using Microsoft.EntityFrameworkCore;
using VillaHub.Application.Interfaces;
using VillaHub.Domain.Entities;

namespace VillaHub.Infrastructure.Persistence.Repositories;

public class VillaRepository : IVillaRepository
{
    private readonly AppDbContext _db;

    public VillaRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(IReadOnlyList<Villa> Items, int TotalCount)> SearchAsync(VillaSearchQueryData query, CancellationToken cancellationToken = default)
    {
        var villasQuery = _db.Villas
            .AsNoTracking()
            .Include(v => v.Images)
            .Include(v => v.VillaAmenities)
            .ThenInclude(va => va.Amenity)
            .Where(v => v.IsActive);

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim();
            villasQuery = villasQuery.Where(v => v.City.Contains(city));
        }

        if (query.MinPrice.HasValue)
        {
            villasQuery = villasQuery.Where(v => v.PricePerNight >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            villasQuery = villasQuery.Where(v => v.PricePerNight <= query.MaxPrice.Value);
        }

        if (query.Guests.HasValue)
        {
            villasQuery = villasQuery.Where(v => v.MaxGuests >= query.Guests.Value);
        }

        var descending = query.SortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase);
        villasQuery = query.SortBy.ToLowerInvariant() switch
        {
            "price" => descending
                ? villasQuery.OrderByDescending(v => v.PricePerNight)
                : villasQuery.OrderBy(v => v.PricePerNight),
            "title" => descending
                ? villasQuery.OrderByDescending(v => v.Title)
                : villasQuery.OrderBy(v => v.Title),
            "guests" => descending
                ? villasQuery.OrderByDescending(v => v.MaxGuests)
                : villasQuery.OrderBy(v => v.MaxGuests),
            _ => descending
                ? villasQuery.OrderByDescending(v => v.CreatedAt)
                : villasQuery.OrderBy(v => v.CreatedAt)
        };

        var totalCount = await villasQuery.CountAsync(cancellationToken);
        var items = await villasQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Villa?> GetByIdAsync(Guid id, bool includeInactive, CancellationToken cancellationToken = default) =>
        _db.Villas
            .AsNoTracking()
            .Include(v => v.Images)
            .Include(v => v.VillaAmenities)
            .ThenInclude(va => va.Amenity)
            .FirstOrDefaultAsync(v => v.Id == id && (includeInactive || v.IsActive), cancellationToken);

    public Task<Villa?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Villas
            .Include(v => v.Images)
            .Include(v => v.VillaAmenities)
            .ThenInclude(va => va.Amenity)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    public async Task AddAsync(Villa villa, CancellationToken cancellationToken = default) =>
        await _db.Villas.AddAsync(villa, cancellationToken);

    public async Task AddImageAsync(VillaImage image, CancellationToken cancellationToken = default) =>
        await _db.VillaImages.AddAsync(image, cancellationToken);

    public void AddVillaAmenity(VillaAmenity villaAmenity) => _db.VillaAmenities.Add(villaAmenity);

    public void RemoveImage(VillaImage image) => _db.VillaImages.Remove(image);

    public async Task<bool> AllAmenitiesExistAsync(IReadOnlyCollection<Guid> amenityIds, CancellationToken cancellationToken = default)
    {
        var ids = amenityIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return true;
        }

        var existingCount = await _db.Amenities.CountAsync(a => ids.Contains(a.Id), cancellationToken);
        return existingCount == ids.Count;
    }

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        _db.Villas.AsNoTracking().CountAsync(cancellationToken);
}
