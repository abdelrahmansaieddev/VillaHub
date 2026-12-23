using Microsoft.Extensions.Logging;
using VillaHub.Application.Common.Email;
using VillaHub.Application.Interfaces;

namespace VillaHub.Infrastructure.Email;

/// <summary>
/// Development-only fallback that writes emails to the console instead of sending them.
/// </summary>
public class LogEmailService : IEmailService
{
    private readonly ILogger<LogEmailService> _logger;

    public LogEmailService(ILogger<LogEmailService> logger)
    {
        _logger = logger;
    }

    public Task<EmailSendResult> SendEmailAsync(
        string to,
        string subject,
        string htmlBody,
        string plainTextBody,
        CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("DEV EMAIL | To: {To} | Subject: {Subject} | {Body}", to, subject, plainTextBody);
        return Task.FromResult(EmailSendResult.DevelopmentFallback());
    }
}
