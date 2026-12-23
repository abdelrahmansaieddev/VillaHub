using Microsoft.AspNetCore.Mvc;
using VillaHub.Web.Models.Api;
using VillaHub.Web.Services;

namespace VillaHub.Web.Controllers;

public abstract class WebControllerBase : Controller
{
    protected string? AccessToken => HttpContext.Session.GetString(SessionKeys.AccessToken);
    protected string? UserRole => HttpContext.Session.GetString(SessionKeys.UserRole);
    protected string? UserName => HttpContext.Session.GetString(SessionKeys.UserName);
    protected string? UserEmail => HttpContext.Session.GetString(SessionKeys.UserEmail);
    protected Guid? UserId => Guid.TryParse(HttpContext.Session.GetString(SessionKeys.UserId), out var id) ? id : null;
    protected bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);
    protected bool IsCustomer => IsAuthenticated && string.Equals(UserRole, "Customer", StringComparison.OrdinalIgnoreCase);
    protected bool IsOwner => IsAuthenticated && string.Equals(UserRole, "Owner", StringComparison.OrdinalIgnoreCase);
    protected bool IsAdmin => IsAuthenticated && string.Equals(UserRole, "Admin", StringComparison.OrdinalIgnoreCase);

    protected void AddApiErrors<T>(ApiResponse<T> response)
    {
        if (response.Errors.Count == 0)
        {
            var message = response.Message ?? "Request failed. Please try again.";
            ModelState.AddModelError(ResolveFieldKey(message), message);
            return;
        }

        foreach (var error in response.Errors)
        {
            ModelState.AddModelError(ResolveFieldKey(error), error);
        }
    }

    protected static string ErrorText<T>(ApiResponse<T> response)
    {
        var message = string.IsNullOrWhiteSpace(response.Message) ? "Request failed. Please try again." : response.Message!;
        return response.Errors.Count == 0 ? message : $"{message} {string.Join(" ", response.Errors)}";
    }

    protected static bool MentionsUnverifiedEmail<T>(ApiResponse<T> response)
    {
        if (!string.IsNullOrWhiteSpace(response.Message)
            && response.Message.Contains("not verified", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return response.Errors.Any(e => e.Contains("not verified", StringComparison.OrdinalIgnoreCase));
    }

    protected string ResolveFieldKey(string error)
    {
        var text = error.ToLowerInvariant();

        // Credential and account-level failures belong in the form summary rather than under one field.
        if (text.Contains("invalid email or password")
            || text.Contains("invalid refresh token")
            || text.Contains("blocked")
            || text.Contains("user not found"))
        {
            return string.Empty;
        }

        if (text.Contains("full name") || text.Contains("name can contain") || text.Contains("name must be"))
        {
            return ExistingField("FullName");
        }

        if (text.Contains("email"))
        {
            return ExistingField("Email");
        }

        if (text.Contains("phone"))
        {
            return ExistingField("PhoneNumber");
        }

        if (text.Contains("role"))
        {
            return ExistingField("Role");
        }

        if (text.Contains("otp") || text.Contains("code"))
        {
            return ExistingField("Code");
        }

        if (text.Contains("password"))
        {
            if (ModelState.ContainsKey("NewPassword"))
            {
                return "NewPassword";
            }

            return ExistingField("Password");
        }

        if (text.Contains("check-out") || text.Contains("checkout"))
        {
            return ExistingField("CheckOut");
        }

        if (text.Contains("check-in") || text.Contains("checkin"))
        {
            return ExistingField("CheckIn");
        }

        if (text.Contains("guest"))
        {
            if (ModelState.ContainsKey("MaxGuests"))
            {
                return "MaxGuests";
            }

            return ExistingField("GuestCount");
        }

        if (text.Contains("title")) return ExistingField("Title");
        if (text.Contains("description")) return ExistingField("Description");
        if (text.Contains("address")) return ExistingField("Address");
        if (text.Contains("city")) return ExistingField("City");
        if (text.Contains("price")) return ExistingField("PricePerNight");
        if (text.Contains("bedroom")) return ExistingField("Bedrooms");
        if (text.Contains("bathroom")) return ExistingField("Bathrooms");
        if (text.Contains("amenit")) return ExistingField("SelectedAmenityIds");

        return string.Empty;
    }

    private string ExistingField(string candidate)
    {
        var key = ModelState.Keys.FirstOrDefault(k =>
            string.Equals(k, candidate, StringComparison.OrdinalIgnoreCase));
        return key ?? string.Empty;
    }
}
