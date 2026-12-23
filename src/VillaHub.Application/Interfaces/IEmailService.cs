using VillaHub.Application.Common.Email;

namespace VillaHub.Application.Interfaces;

public interface IEmailService
{
    Task<EmailSendResult> SendEmailAsync(
        string to,
        string subject,
        string htmlBody,
        string plainTextBody,
        CancellationToken cancellationToken = default);
}
