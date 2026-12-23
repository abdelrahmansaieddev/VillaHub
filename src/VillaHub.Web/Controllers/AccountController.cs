using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using VillaHub.Web.Helpers;
using VillaHub.Web.Models.Api;
using VillaHub.Web.Models.ViewModels;
using VillaHub.Web.Services;

namespace VillaHub.Web.Controllers;

public class AccountController : WebControllerBase
{
    private readonly AuthService _auth;

    public AccountController(AuthService auth)
    {
        _auth = auth;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (IsAuthenticated)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var response = await _auth.LoginAsync(new LoginRequest
        {
            Email = model.Email,
            Password = model.Password
        }, cancellationToken);

        if (!response.Success || response.Data is null)
        {
            if (MentionsUnverifiedEmail(response))
            {
                TempData["Error"] = "Your email is not verified yet. Enter the 6-digit code we sent you, or resend it below.";
                return RedirectToAction(nameof(VerifyOtp), new { email = model.Email });
            }

            AddApiErrors(response);
            return View(model);
        }

        _auth.StoreAuth(response.Data);
        TempData["Success"] = $"Welcome, {response.Data.User.FullName}! You are logged in as {response.Data.User.Role}.";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (IsAuthenticated)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var response = await _auth.RegisterAsync(new RegisterRequest
        {
            FullName = model.FullName,
            Email = model.Email,
            Password = model.Password,
            PhoneNumber = model.PhoneNumber,
            Role = model.Role
        }, cancellationToken);

        if (!response.Success || response.Data is null)
        {
            AddApiErrors(response);
            return View(model);
        }

        TempData["Success"] = response.Message;
        if (!string.IsNullOrWhiteSpace(response.Data.DevelopmentHint))
        {
            TempData["DevHint"] = response.Data.DevelopmentHint;
        }

        var email = string.IsNullOrWhiteSpace(response.Data.Email) ? model.Email : response.Data.Email;
        return RedirectToAction(nameof(VerifyOtp), new { email });
    }

    [HttpGet]
    public IActionResult VerifyOtp(string? email = null)
    {
        if (IsAuthenticated)
        {
            return RedirectToAction("Index", "Home");
        }

        var model = new VerifyOtpViewModel
        {
            Email = email ?? string.Empty,
            DevHint = TempData["DevHint"] as string
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var response = await _auth.VerifyOtpAsync(new VerifyOtpRequest
        {
            Email = model.Email,
            Code = model.Code
        }, cancellationToken);

        if (!response.Success)
        {
            AddApiErrors(response);
            return View(model);
        }

        TempData["Success"] = "Email verified successfully. You can sign in now.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendOtp(string email, CancellationToken cancellationToken)
    {
        if (!IsValidEmail(email))
        {
            TempData["Error"] = "Enter a valid email address to resend the OTP.";
            return RedirectToAction(nameof(Register));
        }

        var response = await _auth.ResendOtpAsync(new ResendOtpRequest { Email = email }, cancellationToken);
        if (response.Success)
        {
            var text = !string.IsNullOrWhiteSpace(response.Data) ? response.Data! : response.Message ?? "A new OTP has been sent.";
            TempData["Success"] = text;
            if (text.Contains("Development code", StringComparison.OrdinalIgnoreCase))
            {
                TempData["DevHint"] = text;
            }
        }
        else
        {
            TempData["Error"] = ErrorText(response);
        }

        return RedirectToAction(nameof(VerifyOtp), new { email });
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        if (IsAuthenticated)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var response = await _auth.ForgotPasswordAsync(new ForgotPasswordRequest { Email = model.Email }, cancellationToken);
        if (!response.Success)
        {
            AddApiErrors(response);
            return View(model);
        }

        var text = !string.IsNullOrWhiteSpace(response.Data) ? response.Data! : response.Message ?? "Password reset code sent. Enter it below with your new password.";
        TempData["Success"] = text;
        if (text.Contains("Development code", StringComparison.OrdinalIgnoreCase))
        {
            TempData["DevHint"] = text;
        }

        return RedirectToAction(nameof(ResetPassword), new { email = model.Email });
    }

    [HttpGet]
    public IActionResult ResetPassword(string? email = null)
    {
        if (IsAuthenticated)
        {
            return RedirectToAction("Index", "Home");
        }

        var model = new ResetPasswordViewModel
        {
            Email = email ?? string.Empty,
            DevHint = TempData["DevHint"] as string
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var response = await _auth.ResetPasswordAsync(new ResetPasswordRequest
        {
            Email = model.Email,
            Code = model.Code,
            NewPassword = model.NewPassword
        }, cancellationToken);

        if (!response.Success)
        {
            AddApiErrors(response);
            return View(model);
        }

        TempData["Success"] = "Password reset successfully. Sign in with your new password.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendResetOtp(string email, CancellationToken cancellationToken)
    {
        if (!IsValidEmail(email))
        {
            TempData["Error"] = "Enter a valid email address to resend the reset code.";
            return RedirectToAction(nameof(ForgotPassword));
        }

        var response = await _auth.ForgotPasswordAsync(new ForgotPasswordRequest { Email = email }, cancellationToken);
        if (response.Success)
        {
            var text = !string.IsNullOrWhiteSpace(response.Data) ? response.Data! : response.Message ?? "A new reset code has been sent.";
            TempData["Success"] = text;
            if (text.Contains("Development code", StringComparison.OrdinalIgnoreCase))
            {
                TempData["DevHint"] = text;
            }
        }
        else
        {
            TempData["Error"] = ErrorText(response);
        }

        return RedirectToAction(nameof(ResetPassword), new { email });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await _auth.LogoutAsync(cancellationToken);
        TempData["Success"] = "You have been logged out.";
        return RedirectToAction("Index", "Home");
    }

    private static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email)
        && Regex.IsMatch(email.Trim(), WebValidation.EmailPattern, RegexOptions.CultureInvariant);
}
