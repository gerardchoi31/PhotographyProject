namespace BadCousins.Application.Accounts;

/// <summary>What the photographer entered, not yet checked.</summary>
public sealed record PasswordChange(string? CurrentPassword, string? NewPassword, string? ConfirmPassword);
