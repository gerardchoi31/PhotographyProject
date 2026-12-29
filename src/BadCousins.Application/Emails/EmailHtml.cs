namespace BadCousins.Application.Emails;

/// <summary>The HTML version of an email, with the images it shows.</summary>
public sealed record EmailHtml(string Body, IReadOnlyList<EmailImage> Images);
