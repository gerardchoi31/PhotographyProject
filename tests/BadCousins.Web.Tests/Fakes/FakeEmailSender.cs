using BadCousins.Application.Emails;

namespace BadCousins.Web.Tests.Fakes;

internal sealed class FakeEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];

    public bool IsAccepting { get; set; } = true;

    public Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        Sent.Add(message);
        return Task.FromResult(IsAccepting);
    }
}
