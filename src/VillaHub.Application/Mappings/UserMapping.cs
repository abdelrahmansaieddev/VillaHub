using VillaHub.Application.DTOs.Users;
using VillaHub.Domain.Entities;

namespace VillaHub.Application.Mappings;

public static class UserMapping
{
    public static UserDto ToDto(this User user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        Role = user.Role.ToString(),
        IsBlocked = user.IsBlocked,
        CreatedAt = user.CreatedAt
    };
}
