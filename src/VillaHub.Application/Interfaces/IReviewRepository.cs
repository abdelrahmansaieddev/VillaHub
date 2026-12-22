using VillaHub.Domain.Entities;

namespace VillaHub.Application.Interfaces;

public interface IReviewRepository
{
    Task<Review?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsForBookingAsync(Guid bookingId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Review> Items, int TotalCount)> GetByVillaAsync(Guid villaId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, VillaRatingSummary>> GetVillaRatingSummariesAsync(IReadOnlyCollection<Guid> villaIds, CancellationToken cancellationToken = default);
    Task AddAsync(Review review, CancellationToken cancellationToken = default);
}

public class VillaRatingSummary
{
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
}
