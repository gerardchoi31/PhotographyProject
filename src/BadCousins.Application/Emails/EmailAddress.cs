using System.Net.Mail;

namespace BadCousins.Application.Emails;

public static class EmailAddress
{
    /// <summary>Whether the value is one plain address, without a display name, a second address or a line break.</summary>
    public static bool IsValid(string? value) =>
        value is not null
        && !value.Any(char.IsControl)
        && MailAddress.TryCreate(value, out var address)
        && address.Address == value;
}
