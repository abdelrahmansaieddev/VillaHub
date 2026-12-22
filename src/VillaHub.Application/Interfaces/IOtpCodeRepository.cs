using VillaHub.Domain.Entities;

namespace VillaHub.Application.Interfaces;

public interface IOtpCodeRepository
{
    Task<OtpCode?> GetLatestActiveAsync(Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(OtpCode otpCode, CancellationToken cancellationToken = default);
    Task InvalidateActiveAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> HasVerifiedOtpAsync(Guid userId, CancellationToken cancellationToken = default);
}
