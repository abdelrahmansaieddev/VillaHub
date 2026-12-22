using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VillaHub.Application.DTOs.Villas;
using VillaHub.Application.Interfaces;

namespace VillaHub.API.Controllers;

[Route("api/[controller]")]
public class VillasController : ApiControllerBase
{
    private readonly IVillaService _villaService;

    public VillasController(IVillaService villaService)
    {
        _villaService = villaService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Search([FromQuery] VillaSearchQuery query, CancellationToken cancellationToken)
    {
        var result = await _villaService.SearchAsync(query, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _villaService.GetByIdAsync(id, cancellationToken);
        return FromResult(result);
    }

    [HttpPost]
    [Authorize(Policy = "OwnerOrAdmin")]
    public async Task<IActionResult> Create([FromBody] CreateVillaRequest request, CancellationToken cancellationToken)
    {
        var result = await _villaService.CreateAsync(CurrentUserId, CurrentUserRole, request, cancellationToken);
        return FromResult(result, StatusCodes.Status201Created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "OwnerOrAdmin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateVillaRequest request, CancellationToken cancellationToken)
    {
        var result = await _villaService.UpdateAsync(id, CurrentUserId, CurrentUserRole, request, cancellationToken);
        return FromResult(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "OwnerOrAdmin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _villaService.DeleteAsync(id, CurrentUserId, CurrentUserRole, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("{id:guid}/images")]
    [Authorize(Policy = "OwnerOrAdmin")]
    public async Task<IActionResult> UploadImage(Guid id, [FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return BadRequest(Application.Common.ApiResponse<object>.Fail("Image file is required."));
        }

        await using var stream = file.OpenReadStream();
        var result = await _villaService.UploadImageAsync(
            id,
            CurrentUserId,
            CurrentUserRole,
            stream,
            file.FileName,
            file.ContentType,
            file.Length,
            cancellationToken);

        return FromResult(result, StatusCodes.Status201Created);
    }

    [HttpDelete("{id:guid}/images/{imageId:guid}")]
    [Authorize(Policy = "OwnerOrAdmin")]
    public async Task<IActionResult> DeleteImage(Guid id, Guid imageId, CancellationToken cancellationToken)
    {
        var result = await _villaService.DeleteImageAsync(id, imageId, CurrentUserId, CurrentUserRole, cancellationToken);
        return FromResult(result);
    }

    [HttpPut("{id:guid}/images/{imageId:guid}/set-main")]
    [Authorize(Policy = "OwnerOrAdmin")]
    public async Task<IActionResult> SetMainImage(Guid id, Guid imageId, CancellationToken cancellationToken)
    {
        var result = await _villaService.SetMainImageAsync(id, imageId, CurrentUserId, CurrentUserRole, cancellationToken);
        return FromResult(result);
    }
}
