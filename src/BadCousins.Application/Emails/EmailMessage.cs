namespace BadCousins.Application.Emails;

/// <summary>A plain text email to exactly one address.</summary>
public sealed record EmailMessage(string To, string ReplyTo, string Subject, string Body)
{
    public IReadOnlyList<EmailAttachment> Attachments { get; init; } = [];
}
