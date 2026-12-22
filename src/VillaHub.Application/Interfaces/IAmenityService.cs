using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Amenities;

namespace VillaHub.Application.Interfaces;

public interface IAmenityService
{
    Task<Result<IReadOnlyList<AmenityDto>>> GetAllAsync(CancellationToken cancellationToken = default);
}
