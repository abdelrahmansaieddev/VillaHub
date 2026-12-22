using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VillaHub.Application.DTOs.Bookings;
using VillaHub.Application.Interfaces;

namespace VillaHub.API.Controllers;

[Authorize]
[Route("api/[controller]")]
public class BookingsController : ApiControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpPost]
    [Authorize(Policy = "CustomerOnly")]
    public async Task<IActionResult> Create([FromBody] CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var result = await _bookingService.CreateAsync(CurrentUserId, CurrentUserRole, request, cancellationToken);
        return FromResult(result, StatusCodes.Status201Created);
    }

    [HttpGet("my")]
    [Authorize(Policy = "CustomerOnly")]
    public async Task<IActionResult> GetMy([FromQuery] BookingQuery query, CancellationToken cancellationToken)
    {
        var result = await _bookingService.GetMyAsync(CurrentUserId, CurrentUserRole, query, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("owner")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> GetOwner([FromQuery] BookingQuery query, CancellationToken cancellationToken)
    {
        var result = await _bookingService.GetOwnerAsync(CurrentUserId, CurrentUserRole, query, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bookingService.GetByIdAsync(id, CurrentUserId, CurrentUserRole, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bookingService.ConfirmAsync(id, CurrentUserId, CurrentUserRole, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bookingService.RejectAsync(id, CurrentUserId, CurrentUserRole, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var result = await _bookingService.CancelAsync(id, CurrentUserId, CurrentUserRole, cancellationToken);
        return FromResult(result);
    }
}
