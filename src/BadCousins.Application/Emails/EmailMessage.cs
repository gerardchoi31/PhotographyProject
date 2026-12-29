namespace BadCousins.Application.Emails;

/// <summary>An email to exactly one address, in plain text.</summary>
public sealed record EmailMessage(string To, string ReplyTo, string Subject, string Body)
{
    /// <summary>The same email as HTML, for apps that can show it, or null when it is only plain text.</summary>
    public EmailHtml? Html { get; init; }
}
