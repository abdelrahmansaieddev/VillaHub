using VillaHub.Application.Common;
using VillaHub.Application.DTOs.Admin;
using VillaHub.Application.DTOs.Bookings;
using VillaHub.Application.DTOs.Users;

namespace VillaHub.Application.Interfaces;

public interface IAdminService
{
    Task<Result<PagedResult<UserDto>>> GetUsersAsync(string role, AdminUserQuery query, CancellationToken cancellationToken = default);
    Task<Result<UserDto>> BlockUserAsync(Guid id, string role, CancellationToken cancellationToken = default);
    Task<Result<UserDto>> UnblockUserAsync(Guid id, string role, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<BookingDto>>> GetBookingsAsync(string role, BookingQuery query, CancellationToken cancellationToken = default);
    Task<Result<AdminStatsDto>> GetStatsAsync(string role, CancellationToken cancellationToken = default);
}
