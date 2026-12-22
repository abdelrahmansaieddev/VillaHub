using VillaHub.Domain.Entities;

namespace VillaHub.Application.Interfaces;

public interface IVillaRepository
{
    Task<(IReadOnlyList<Villa> Items, int TotalCount)> SearchAsync(VillaSearchQueryData query, CancellationToken cancellationToken = default);
    Task<Villa?> GetByIdAsync(Guid id, bool includeInactive, CancellationToken cancellationToken = default);
    Task<Villa?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Villa villa, CancellationToken cancellationToken = default);
    Task AddImageAsync(VillaImage image, CancellationToken cancellationToken = default);
    void AddVillaAmenity(VillaAmenity villaAmenity);
    void RemoveImage(VillaImage image);
    Task<bool> AllAmenitiesExistAsync(IReadOnlyCollection<Guid> amenityIds, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
}

public class VillaSearchQueryData
{
    public string? City { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public int? Guests { get; set; }
    public string SortBy { get; set; } = "createdAt";
    public string SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
