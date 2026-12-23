using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using VillaHub.Application.Common.Email;
using VillaHub.Application.Common.Settings;
using VillaHub.Application.Interfaces;

namespace VillaHub.Infrastructure.Email;

public class SmtpEmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<SmtpEmailService> _logger;
    private readonly bool _isDevelopment;

    public SmtpEmailService(
        IOptions<EmailSettings> options,
        ILogger<SmtpEmailService> logger,
        bool isDevelopment)
    {
        _settings = options.Value;
        _logger = logger;
        _isDevelopment = isDevelopment;
    }

    public async Task<EmailSendResult> SendEmailAsync(
        string to,
        string subject,
        string htmlBody,
        string plainTextBody,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured())
        {
            if (_isDevelopment)
            {
                _logger.LogWarning(
                    "DEV EMAIL | To: {To} | Subject: {Subject} | {Body}",
                    to,
                    subject,
                    plainTextBody);
                return EmailSendResult.DevelopmentFallback();
            }

            const string error = "EmailSettings are not configured. Email was not sent.";
            _logger.LogCritical(
                "EMAIL NOT SENT | EmailSettings are not configured in Production. To: {To} | Subject: {Subject}",
                to,
                subject);
            return EmailSendResult.Failed(error);
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(
                string.IsNullOrWhiteSpace(_settings.FromName) ? "VillaHub" : _settings.FromName.Trim(),
                _settings.FromEmail.Trim()));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;

            var body = new BodyBuilder
            {
                HtmlBody = htmlBody,
                TextBody = plainTextBody
            };
            message.Body = body.ToMessageBody();

            using var client = new SmtpClient
            {
                Timeout = 20000
            };

            var secureSocketOptions = !_settings.UseSsl
                ? SecureSocketOptions.None
                : SecureSocketOptions.Auto;

            await client.ConnectAsync(_settings.Host.Trim(), _settings.Port, secureSocketOptions, cancellationToken);

            if (!string.IsNullOrWhiteSpace(_settings.Username))
            {
                await client.AuthenticateAsync(_settings.Username.Trim(), _settings.Password, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Email sent to {To} with subject {Subject}.", to, subject);
            return EmailSendResult.Success();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To} with subject {Subject}.", to, subject);
            return EmailSendResult.Failed("Failed to send email.");
        }
    }

    private bool IsConfigured()
    {
        if (IsMissing(_settings.Host) || IsMissing(_settings.FromEmail) || _settings.Port <= 0)
        {
            return false;
        }

        var hasUsername = !IsMissing(_settings.Username);
        var hasPassword = !IsMissing(_settings.Password);
        return hasUsername == hasPassword;
    }

    private static bool IsMissing(string? value) =>
        string.IsNullOrWhiteSpace(value)
        || value.Contains("REPLACE", StringComparison.OrdinalIgnoreCase)
        || value.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase)
        || value.Contains("YOUR_", StringComparison.OrdinalIgnoreCase);
}
