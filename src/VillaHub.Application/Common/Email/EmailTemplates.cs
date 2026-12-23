using System.Globalization;
using System.Net;

namespace VillaHub.Application.Common.Email;

/// <summary>
/// Branded HTML and plain-text email templates. All user-provided values are HTML encoded.
/// </summary>
public static class EmailTemplates
{
    private const string Brand = "VillaHub";
    private const string Accent = "#0e6b5c";
    private const string Ink = "#14212b";
    private const string Muted = "#64748b";
    private const string Sand = "#f7f4ef";

    public static EmailTemplate VerifyOtp(string fullName, string code, int expiryMinutes) =>
        OtpEmail(
            fullName,
            "Verify your VillaHub email",
            "Confirm your email address",
            "Use the verification code below to activate your VillaHub account.",
            code,
            expiryMinutes,
            "If you did not create a VillaHub account, you can safely ignore this email.");

    public static EmailTemplate ResetPassword(string fullName, string code, int expiryMinutes) =>
        OtpEmail(
            fullName,
            "Reset your VillaHub password",
            "Reset your password",
            "We received a request to reset your VillaHub password. Use the code below to choose a new password.",
            code,
            expiryMinutes,
            "If you did not request a password reset, you can safely ignore this email. Your password has not changed.");

    public static EmailTemplate BookingConfirmed(
        string fullName,
        string villaTitle,
        DateTime checkIn,
        DateTime checkOut,
        int nights,
        decimal totalPrice)
    {
        var details = $"""
            <p style="margin:0 0 8px;color:{Ink};font-size:15px;line-height:1.6;">Hi {Encode(fullName)},</p>
            <p style="margin:0 0 20px;color:{Muted};font-size:15px;line-height:1.6;">Great news! Your booking has been confirmed by the owner.</p>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="border:1px solid #e7e2da;border-radius:12px;border-collapse:separate;overflow:hidden;">
              <tr><td style="padding:14px 18px;background:{Sand};font-size:13px;color:{Muted};">Villa</td><td style="padding:14px 18px;background:{Sand};font-size:14px;color:{Ink};font-weight:700;text-align:right;">{Encode(villaTitle)}</td></tr>
              <tr><td style="padding:14px 18px;font-size:13px;color:{Muted};">Check-in</td><td style="padding:14px 18px;font-size:14px;color:{Ink};text-align:right;">{FormatDate(checkIn)}</td></tr>
              <tr><td style="padding:14px 18px;background:{Sand};font-size:13px;color:{Muted};">Check-out</td><td style="padding:14px 18px;background:{Sand};font-size:14px;color:{Ink};text-align:right;">{FormatDate(checkOut)}</td></tr>
              <tr><td style="padding:14px 18px;font-size:13px;color:{Muted};">Nights</td><td style="padding:14px 18px;font-size:14px;color:{Ink};text-align:right;">{nights}</td></tr>
              <tr><td style="padding:14px 18px;background:{Sand};font-size:13px;color:{Muted};">Total price</td><td style="padding:14px 18px;background:{Sand};font-size:14px;color:{Accent};font-weight:700;text-align:right;">{FormatMoney(totalPrice)}</td></tr>
            </table>
            <p style="margin:20px 0 0;color:{Muted};font-size:13px;line-height:1.6;">We look forward to hosting you. You can view the booking anytime under My Bookings.</p>
            """;

        var plain = $"""
            Hi {fullName},

            Great news! Your booking has been confirmed by the owner.

            Villa: {villaTitle}
            Check-in: {FormatDate(checkIn)}
            Check-out: {FormatDate(checkOut)}
            Nights: {nights}
            Total price: {FormatMoney(totalPrice)}

            We look forward to hosting you.
            """;

        return Build($"Booking confirmed - {villaTitle}", "Your stay is confirmed", details, plain);
    }

    public static EmailTemplate BookingRejected(
        string fullName,
        string villaTitle,
        DateTime checkIn,
        DateTime checkOut)
    {
        var details = $"""
            <p style="margin:0 0 8px;color:{Ink};font-size:15px;line-height:1.6;">Hi {Encode(fullName)},</p>
            <p style="margin:0 0 20px;color:{Muted};font-size:15px;line-height:1.6;">Unfortunately, the owner could not accept your booking request for the dates below. No payment was taken.</p>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="border:1px solid #e7e2da;border-radius:12px;border-collapse:separate;overflow:hidden;">
              <tr><td style="padding:14px 18px;background:{Sand};font-size:13px;color:{Muted};">Villa</td><td style="padding:14px 18px;background:{Sand};font-size:14px;color:{Ink};font-weight:700;text-align:right;">{Encode(villaTitle)}</td></tr>
              <tr><td style="padding:14px 18px;font-size:13px;color:{Muted};">Check-in</td><td style="padding:14px 18px;font-size:14px;color:{Ink};text-align:right;">{FormatDate(checkIn)}</td></tr>
              <tr><td style="padding:14px 18px;background:{Sand};font-size:13px;color:{Muted};">Check-out</td><td style="padding:14px 18px;background:{Sand};font-size:14px;color:{Ink};text-align:right;">{FormatDate(checkOut)}</td></tr>
            </table>
            <p style="margin:20px 0 0;color:{Muted};font-size:13px;line-height:1.6;">There are plenty of other villas waiting for you on VillaHub.</p>
            """;

        var plain = $"""
            Hi {fullName},

            Unfortunately, the owner could not accept your booking request.

            Villa: {villaTitle}
            Check-in: {FormatDate(checkIn)}
            Check-out: {FormatDate(checkOut)}

            No payment was taken. There are plenty of other villas waiting for you on VillaHub.
            """;

        return Build($"Booking request rejected - {villaTitle}", "Booking request update", details, plain);
    }

    private static EmailTemplate OtpEmail(
        string fullName,
        string subject,
        string heading,
        string intro,
        string code,
        int expiryMinutes,
        string footnote)
    {
        var details = $"""
            <p style="margin:0 0 8px;color:{Ink};font-size:15px;line-height:1.6;">Hi {Encode(fullName)},</p>
            <p style="margin:0 0 22px;color:{Muted};font-size:15px;line-height:1.6;">{Encode(intro)}</p>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 20px;">
              <tr>
                <td align="center" style="padding:22px 12px;background:{Sand};border:1px solid #e7e2da;border-radius:14px;">
                  <div style="font-size:12px;letter-spacing:2px;text-transform:uppercase;color:{Muted};margin-bottom:8px;">Your code</div>
                  <div style="font-family:'Courier New',Consolas,monospace;font-size:38px;line-height:1;font-weight:700;letter-spacing:12px;color:{Accent};">{Encode(code)}</div>
                </td>
              </tr>
            </table>
            <p style="margin:0 0 8px;color:{Ink};font-size:14px;line-height:1.6;"><strong>This code expires in {expiryMinutes} minutes.</strong></p>
            <p style="margin:0;color:{Muted};font-size:13px;line-height:1.6;">{Encode(footnote)}</p>
            """;

        var plain = $"""
            Hi {fullName},

            {intro}

            Your VillaHub code is {code}. It expires in {expiryMinutes} minutes.

            {footnote}
            """;

        return Build(subject, heading, details, plain);
    }

    private static EmailTemplate Build(string subject, string heading, string detailsHtml, string plainText)
    {
        var html = $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
              <meta charset="utf-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1" />
              <title>{Encode(subject)}</title>
            </head>
            <body style="margin:0;padding:0;background:{Sand};font-family:Segoe UI,Arial,Helvetica,sans-serif;color:{Ink};">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:{Sand};padding:28px 12px;">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:600px;background:#ffffff;border-radius:16px;overflow:hidden;border:1px solid #e7e2da;">
                      <tr>
                        <td style="padding:24px 30px;background:{Ink};">
                          <div style="font-family:Georgia,'Times New Roman',serif;font-size:24px;font-weight:700;color:#ffffff;letter-spacing:0.3px;">Villa<span style="color:#e3b85b;">Hub</span></div>
                          <div style="font-size:12px;color:#cbd5e1;margin-top:4px;letter-spacing:0.4px;">Short-stay villa rentals</div>
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:30px;">
                          <h1 style="margin:0 0 18px;font-family:Georgia,'Times New Roman',serif;font-size:24px;line-height:1.25;color:{Ink};font-weight:700;">{Encode(heading)}</h1>
                          {detailsHtml}
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:18px 30px;background:{Sand};border-top:1px solid #e7e2da;">
                          <p style="margin:0;font-size:12px;line-height:1.6;color:{Muted};">This is an automated message from {Brand}. Please do not reply to this email.</p>
                          <p style="margin:4px 0 0;font-size:12px;line-height:1.6;color:{Muted};">&copy; {DateTime.UtcNow.Year} {Brand}. All rights reserved.</p>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        return new EmailTemplate
        {
            Subject = subject,
            HtmlBody = html,
            PlainTextBody = plainText
        };
    }

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    private static string FormatDate(DateTime value) =>
        value.ToString("ddd, MMM d, yyyy", CultureInfo.InvariantCulture);

    private static string FormatMoney(decimal value) =>
        "$" + value.ToString("0.00", CultureInfo.InvariantCulture);
}
