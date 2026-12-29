using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Text;
using BadCousins.Application.Emails;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BadCousins.Infrastructure.Emails;

internal sealed class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    public async Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.IsComplete)
        {
            logger.LogWarning("An email was not sent because the Email settings are not filled in.");
            return false;
        }

        try
        {
            using var mail = new MailMessage(
                new MailAddress(settings.FromAddress!, settings.FromName), new MailAddress(message.To))
            {
                Subject = message.Subject,
                Body = message.Body,
                BodyEncoding = Encoding.UTF8
            };
            mail.ReplyToList.Add(new MailAddress(message.ReplyTo));

            foreach (var file in message.Attachments)
            {
                mail.Attachments.Add(new Attachment(new MemoryStream(file.Content), file.FileName, file.ContentType));
            }

            using var client = new SmtpClient(settings.Host, settings.Port)
            {
                // The email is refused rather than sent unencrypted when the server has no TLS.
                EnableSsl = true,
                Credentials = new NetworkCredential(settings.UserName, settings.Password)
            };
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_timeout);

            await client.SendMailAsync(mail, timeout.Token);
            return true;
        }
        catch (Exception exception)
        {
            // The exception itself is left out, because a mail server's reply can repeat the customer's address.
            logger.LogWarning("An email was not sent: {Reason}.", Describe(exception));
            return false;
        }
    }

    private static string Describe(Exception exception) =>
        exception switch
        {
            OperationCanceledException => "the mail server took too long or the request was cancelled",
            SmtpException { InnerException: { } inner } smtp => $"SMTP status {smtp.StatusCode}, {Describe(inner)}",
            SmtpException smtp => $"SMTP status {smtp.StatusCode}",
            SocketException socket => $"network error {socket.SocketErrorCode}",
            { InnerException: { } inner } => $"{exception.GetType().Name}, {Describe(inner)}",
            _ => exception.GetType().Name
        };
}
