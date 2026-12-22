using Microsoft.AspNetCore.Mvc;
using VillaHub.Application.Common;

namespace VillaHub.API.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult FromResult<T>(Result<T> result, int successStatusCode = StatusCodes.Status200OK)
    {
        if (result.IsSuccess)
        {
            var response = ApiResponse<T>.Ok(result.Data, result.Message);
            return successStatusCode == StatusCodes.Status201Created
                ? StatusCode(StatusCodes.Status201Created, response)
                : Ok(response);
        }

        var statusCode = result.Status switch
        {
            ResultStatus.ValidationError => StatusCodes.Status400BadRequest,
            ResultStatus.Unauthorized => StatusCodes.Status401Unauthorized,
            ResultStatus.Forbidden => StatusCodes.Status403Forbidden,
            ResultStatus.NotFound => StatusCodes.Status404NotFound,
            ResultStatus.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return StatusCode(statusCode, ApiResponse<T>.Fail(result.Message ?? "Request failed.", result.Errors));
    }

    protected Guid CurrentUserId =>
        Guid.Parse(User.FindFirst("sub")?.Value ?? throw new InvalidOperationException("User id claim is missing."));

    protected string CurrentUserRole =>
        User.FindFirst("role")?.Value ?? string.Empty;
}
