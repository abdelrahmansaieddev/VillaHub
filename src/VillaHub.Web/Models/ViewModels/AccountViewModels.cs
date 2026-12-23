using System.ComponentModel.DataAnnotations;
using VillaHub.Web.Helpers;

namespace VillaHub.Web.Models.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [StringLength(256, ErrorMessage = "Email must not exceed 256 characters.")]
    [RegularExpression(WebValidation.EmailPattern, ErrorMessage = WebValidation.EmailErrorMessage)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(200, ErrorMessage = "Full name must not exceed 200 characters.")]
    [MinLength(3, ErrorMessage = "Full name must be at least 3 characters.")]
    [RegularExpression(WebValidation.FullNamePattern, ErrorMessage = WebValidation.FullNameErrorMessage)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [StringLength(256, ErrorMessage = "Email must not exceed 256 characters.")]
    [RegularExpression(WebValidation.EmailPattern, ErrorMessage = WebValidation.EmailErrorMessage)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "Phone number must not exceed 30 characters.")]
    [RegularExpression(WebValidation.PhonePattern, ErrorMessage = WebValidation.PhoneErrorMessage)]
    [Display(Name = "Phone number (optional)")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(128, ErrorMessage = "Password must not exceed 128 characters.")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    [RegularExpression(WebValidation.StrongPasswordPattern, ErrorMessage = WebValidation.StrongPasswordErrorMessage)]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role is required.")]
    [RegularExpression("^(Customer|Owner)$", ErrorMessage = "Role must be Customer or Owner.")]
    [Display(Name = "Account type")]
    public string Role { get; set; } = "Customer";
}

public class VerifyOtpViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [RegularExpression(WebValidation.EmailPattern, ErrorMessage = WebValidation.EmailErrorMessage)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "OTP code is required.")]
    [RegularExpression("^[0-9]{6}$", ErrorMessage = "OTP code must be 6 digits.")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP code must be 6 digits.")]
    [Display(Name = "OTP code")]
    public string Code { get; set; } = string.Empty;

    public string? DevHint { get; set; }
}

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [StringLength(256, ErrorMessage = "Email must not exceed 256 characters.")]
    [RegularExpression(WebValidation.EmailPattern, ErrorMessage = WebValidation.EmailErrorMessage)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [RegularExpression(WebValidation.EmailPattern, ErrorMessage = WebValidation.EmailErrorMessage)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "OTP code is required.")]
    [RegularExpression("^[0-9]{6}$", ErrorMessage = "OTP code must be 6 digits.")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "OTP code must be 6 digits.")]
    [Display(Name = "Reset code")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "New password is required.")]
    [StringLength(128, ErrorMessage = "Password must not exceed 128 characters.")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    [RegularExpression(WebValidation.StrongPasswordPattern, ErrorMessage = WebValidation.StrongPasswordErrorMessage)]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your new password.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm new password")]
    public string ConfirmNewPassword { get; set; } = string.Empty;

    public string? DevHint { get; set; }
}
