namespace BadCousins.Application.Emails;

public interface IEmailSender
{
    /// <summary>
    /// Returns true when the mail server accepted the email, which does not mean that it arrived. Returns false
    /// when it was not sent for any reason, including missing settings and a slow server; it does not throw.
    /// </summary>
    Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
