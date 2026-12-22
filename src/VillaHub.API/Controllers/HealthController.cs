using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VillaHub.Application.Common;

namespace VillaHub.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok", service = "VillaHub API" });

    [HttpGet("owner-only")]
    [Authorize(Policy = "OwnerOnly")]
    public IActionResult OwnerOnly() =>
        Ok(ApiResponse<object>.Ok(new { message = "Owner access granted." }, "OwnerOnly policy passed."));
}
