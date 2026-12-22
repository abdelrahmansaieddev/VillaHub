using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Users;

namespace VillaHub.Application.Interfaces;

public interface IUserService
{
    Task<Result<UserDto>> GetMeAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Result<UserDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
}
