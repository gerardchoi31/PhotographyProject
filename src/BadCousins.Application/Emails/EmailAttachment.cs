namespace BadCousins.Application.Emails;

public sealed record EmailAttachment(string FileName, string ContentType, byte[] Content);
