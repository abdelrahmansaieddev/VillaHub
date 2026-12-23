namespace VillaHub.Application.DTOs.Auth;

public class RegisterResponse
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Development-only helper returned when SMTP is not configured. Always null outside Development.
    /// </summary>
    public string? DevelopmentHint { get; set; }
}
