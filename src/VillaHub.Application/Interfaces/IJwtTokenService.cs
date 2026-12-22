using VillaHub.Application.DTOs.Auth;
using VillaHub.Domain.Entities;

namespace VillaHub.Application.Interfaces;

public interface IJwtTokenService
{
    AccessTokenResult GenerateAccessToken(User user);
}
