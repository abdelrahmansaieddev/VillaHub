using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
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

        if (!response.Success)
        {
            AddApiErrors(response);
            return View(model);
        }

        TempData["Success"] = response.Message ?? "Registration successful. Please verify the OTP sent to your email.";
        return RedirectToAction(nameof(VerifyOtp), new { email = model.Email });
    }

    [HttpGet]
    public IActionResult VerifyOtp(string? email = null)
    {
        if (IsAuthenticated)
        {
            return RedirectToAction("Index", "Home");
        }

        var resolvedEmail = email ?? TempData["VerifyEmail"] as string ?? string.Empty;
        return View(new VerifyOtpViewModel { Email = resolvedEmail });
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

        TempData["Success"] = response.Message ?? "Email verified successfully. You can login now.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendOtp(string email, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email))
        {
            TempData["Error"] = "Enter a valid email address to resend the OTP.";
            return RedirectToAction(nameof(Register));
        }

        var response = await _auth.ResendOtpAsync(new ResendOtpRequest { Email = email }, cancellationToken);
        if (response.Success)
        {
            TempData["Success"] = response.Message ?? "A new OTP has been sent.";
        }
        else
        {
            TempData["Error"] = ErrorText(response);
        }

        return RedirectToAction(nameof(VerifyOtp), new { email });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await _auth.LogoutAsync(cancellationToken);
        TempData["Success"] = "You have been logged out.";
        return RedirectToAction("Index", "Home");
    }
}
