namespace VillaHub.Web.Helpers;

public static class WebValidation
{
    public const string EmailPattern =
        @"^[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+)*@(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,}$";

    public const string FullNamePattern = @"^[A-Za-z\u0600-\u06FF]+(?:\s+[A-Za-z\u0600-\u06FF]+)*$";
    public const string PhonePattern = @"^\+?[0-9][0-9\s\-()]{6,19}$";
    public const string StrongPasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9\s]).{8,128}$";

    public const string EmailErrorMessage = "Enter a valid email address (for example, name@example.com).";
    public const string FullNameErrorMessage = "Full name can contain letters and spaces only.";
    public const string PhoneErrorMessage = "Phone number format is invalid. Use digits, spaces, +, -, or parentheses (7-20 characters).";
    public const string StrongPasswordErrorMessage = "Password must include an uppercase letter, a lowercase letter, a digit and a special character.";
}
