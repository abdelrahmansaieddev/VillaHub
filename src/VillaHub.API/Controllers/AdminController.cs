using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VillaHub.Application.DTOs.Admin;
using VillaHub.Application.DTOs.Bookings;
using VillaHub.Application.Interfaces;

namespace VillaHub.API.Controllers;

[Authorize(Policy = "AdminOnly")]
[Route("api/[controller]")]
public class AdminController : ApiControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers([FromQuery] AdminUserQuery query, CancellationToken cancellationToken)
    {
        var result = await _adminService.GetUsersAsync(CurrentUserRole, query, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("users/{id:guid}/block")]
    public async Task<IActionResult> BlockUser(Guid id, CancellationToken cancellationToken)
    {
        var result = await _adminService.BlockUserAsync(id, CurrentUserRole, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("users/{id:guid}/unblock")]
    public async Task<IActionResult> UnblockUser(Guid id, CancellationToken cancellationToken)
    {
        var result = await _adminService.UnblockUserAsync(id, CurrentUserRole, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("bookings")]
    public async Task<IActionResult> GetBookings([FromQuery] BookingQuery query, CancellationToken cancellationToken)
    {
        var result = await _adminService.GetBookingsAsync(CurrentUserRole, query, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        var result = await _adminService.GetStatsAsync(CurrentUserRole, cancellationToken);
        return FromResult(result);
    }
}
