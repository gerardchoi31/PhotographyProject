namespace BadCousins.Application.Emails;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string? Host { get; set; }

    /// <summary>A port that starts unencrypted and then switches to TLS. Port 465 works differently and cannot be used.</summary>
    public int Port { get; set; } = 587;

    public string? UserName { get; set; }

    public string? Password { get; set; }

    public string? FromAddress { get; set; }

    public string FromName { get; set; } = "Bad Cousins Photography";

    /// <summary>Whether every setting without a default is filled in, so emails can be sent.</summary>
    public bool IsComplete => Required.All(value => !string.IsNullOrWhiteSpace(value));

    /// <summary>Whether every setting without a default is left out, so the site runs without emails.</summary>
    public bool IsEmpty => Required.All(string.IsNullOrWhiteSpace);

    private string?[] Required => [Host, UserName, Password, FromAddress];
}
