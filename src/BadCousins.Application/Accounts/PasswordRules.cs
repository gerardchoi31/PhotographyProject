namespace BadCousins.Application.Accounts;

public static class PasswordRules
{
    public const int MinLength = 12;

    /// <summary>Stops very long text from being sent for hashing.</summary>
    public const int MaxLength = 128;

    /// <summary>Returns what is wrong with a new password, or null when it can be used.</summary>
    internal static string? Check(string? password) => password switch
    {
        _ when string.IsNullOrWhiteSpace(password) => "Enter a new password.",
        { Length: < MinLength } => $"The new password must be at least {MinLength} characters.",
        { Length: > MaxLength } => $"The new password must be {MaxLength} characters or fewer.",
        _ => null
    };
}
