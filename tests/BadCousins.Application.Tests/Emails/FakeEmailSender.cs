using BadCousins.Application.Emails;

namespace BadCousins.Application.Tests.Emails;

internal sealed class FakeEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];

    public bool IsAccepting { get; set; } = true;

    /// <summary>Runs as each email is sent, to check what has happened by then.</summary>
    public Action<CancellationToken> OnSend { get; set; } = _ => { };

    public Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        OnSend(cancellationToken);
        Sent.Add(message);
        return Task.FromResult(IsAccepting);
    }
}
