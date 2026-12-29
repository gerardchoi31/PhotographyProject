namespace BadCousins.Application.Emails;

/// <summary>An image sent inside an email. The HTML shows it with an img whose src is "cid:" and the content ID.</summary>
public sealed record EmailImage(string ContentId, string ContentType, byte[] Content);
