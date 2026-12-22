using VillaHub.Domain.Entities;

namespace VillaHub.Application.Interfaces;

public interface IAmenityRepository
{
    Task<IReadOnlyList<Amenity>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> AllExistAsync(IReadOnlyCollection<Guid> amenityIds, CancellationToken cancellationToken = default);
}
