using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VillaHub.Application.Interfaces;

namespace VillaHub.API.Controllers;

[Route("api/[controller]")]
public class AmenitiesController : ApiControllerBase
{
    private readonly IAmenityService _amenityService;

    public AmenitiesController(IAmenityService amenityService)
    {
        _amenityService = amenityService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _amenityService.GetAllAsync(cancellationToken);
        return FromResult(result);
    }
}
