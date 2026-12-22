using Microsoft.EntityFrameworkCore;
using VillaHub.Application.Interfaces;
using VillaHub.Domain.Entities;

namespace VillaHub.Infrastructure.Persistence.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly AppDbContext _db;

    public ReviewRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Review?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Reviews
            .AsNoTracking()
            .Include(r => r.Customer)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<bool> ExistsForBookingAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
        _db.Reviews.AsNoTracking().AnyAsync(r => r.BookingId == bookingId, cancellationToken);

    public async Task<(IReadOnlyList<Review> Items, int TotalCount)> GetByVillaAsync(
        Guid villaId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Reviews
            .AsNoTracking()
            .Include(r => r.Customer)
            .Where(r => r.VillaId == villaId);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyDictionary<Guid, VillaRatingSummary>> GetVillaRatingSummariesAsync(
        IReadOnlyCollection<Guid> villaIds,
        CancellationToken cancellationToken = default)
    {
        if (villaIds.Count == 0)
        {
            return new Dictionary<Guid, VillaRatingSummary>();
        }

        var ids = villaIds.Distinct().ToList();
        var rows = await _db.Reviews
            .AsNoTracking()
            .Where(r => ids.Contains(r.VillaId))
            .GroupBy(r => r.VillaId)
            .Select(g => new
            {
                VillaId = g.Key,
                Count = g.Count(),
                Average = g.Average(r => (double)r.Rating)
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            r => r.VillaId,
            r => new VillaRatingSummary
            {
                AverageRating = Math.Round(r.Average, 2),
                ReviewCount = r.Count
            });
    }

    public async Task AddAsync(Review review, CancellationToken cancellationToken = default) =>
        await _db.Reviews.AddAsync(review, cancellationToken);
}
