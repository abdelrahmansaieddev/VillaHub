using Microsoft.AspNetCore.Mvc;
using VillaHub.Web.Models.Api;
using VillaHub.Web.Services;

namespace VillaHub.Web.Controllers;

public abstract class WebControllerBase : Controller
{
    protected string? AccessToken => HttpContext.Session.GetString(SessionKeys.AccessToken);
    protected string? UserRole => HttpContext.Session.GetString(SessionKeys.UserRole);
    protected string? UserName => HttpContext.Session.GetString(SessionKeys.UserName);
    protected Guid? UserId => Guid.TryParse(HttpContext.Session.GetString(SessionKeys.UserId), out var id) ? id : null;
    protected bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);
    protected bool IsCustomer => IsAuthenticated && string.Equals(UserRole, "Customer", StringComparison.OrdinalIgnoreCase);
    protected bool IsOwner => IsAuthenticated && string.Equals(UserRole, "Owner", StringComparison.OrdinalIgnoreCase);

    protected void AddApiErrors<T>(ApiResponse<T> response)
    {
        if (response.Errors.Count > 0)
        {
            foreach (var error in response.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }
        else
        {
            ModelState.AddModelError(string.Empty, response.Message ?? "Request failed. Please try again.");
        }
    }

    protected static string ErrorText<T>(ApiResponse<T> response)
    {
        var message = string.IsNullOrWhiteSpace(response.Message) ? "Request failed. Please try again." : response.Message!;
        return response.Errors.Count == 0 ? message : $"{message} {string.Join(" ", response.Errors)}";
    }
}
