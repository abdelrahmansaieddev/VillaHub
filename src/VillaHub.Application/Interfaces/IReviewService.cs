using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Reviews;

namespace VillaHub.Application.Interfaces;

public interface IReviewService
{
    Task<Result<ReviewDto>> CreateAsync(Guid userId, string role, CreateReviewRequest request, CancellationToken cancellationToken = default);
    Task<Result<VillaReviewsDto>> GetByVillaAsync(Guid villaId, ReviewQuery query, CancellationToken cancellationToken = default);
}
