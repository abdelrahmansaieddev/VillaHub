using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Amenities;
using VillaHub.Application.Interfaces;

namespace VillaHub.Application.Services;

public class AmenityService : IAmenityService
{
    private readonly IAmenityRepository _amenities;

    public AmenityService(IAmenityRepository amenities)
    {
        _amenities = amenities;
    }

    public async Task<Result<IReadOnlyList<AmenityDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var amenities = await _amenities.GetAllAsync(cancellationToken);
        IReadOnlyList<AmenityDto> result = amenities
            .OrderBy(a => a.Name)
            .Select(a => new AmenityDto { Id = a.Id, Name = a.Name })
            .ToList();

        return Result<IReadOnlyList<AmenityDto>>.Success(result);
    }
}
