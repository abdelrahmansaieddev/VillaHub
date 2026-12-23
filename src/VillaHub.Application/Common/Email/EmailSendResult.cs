namespace VillaHub.Application.Common.Email;

public class EmailSendResult
{
    public bool Sent { get; init; }
    public bool UsedDevelopmentFallback { get; init; }
    public string? Error { get; init; }

    public static EmailSendResult Success() => new() { Sent = true };

    public static EmailSendResult DevelopmentFallback() => new() { Sent = false, UsedDevelopmentFallback = true };

    public static EmailSendResult Failed(string error) => new() { Sent = false, Error = error };
}

public class EmailTemplate
{
    public string Subject { get; init; } = string.Empty;
    public string HtmlBody { get; init; } = string.Empty;
    public string PlainTextBody { get; init; } = string.Empty;
}
