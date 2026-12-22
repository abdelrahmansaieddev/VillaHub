using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VillaHub.Application.DTOs.Reviews;
using VillaHub.Application.Interfaces;

namespace VillaHub.API.Controllers;

[Route("api/[controller]")]
public class ReviewsController : ApiControllerBase
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpPost]
    [Authorize(Policy = "CustomerOnly")]
    public async Task<IActionResult> Create([FromBody] CreateReviewRequest request, CancellationToken cancellationToken)
    {
        var result = await _reviewService.CreateAsync(CurrentUserId, CurrentUserRole, request, cancellationToken);
        return FromResult(result, StatusCodes.Status201Created);
    }

    [HttpGet("/api/villas/{villaId:guid}/reviews")]
    [AllowAnonymous]
    public async Task<IActionResult> GetByVilla(Guid villaId, [FromQuery] ReviewQuery query, CancellationToken cancellationToken)
    {
        var result = await _reviewService.GetByVillaAsync(villaId, query, cancellationToken);
        return FromResult(result);
    }
}
