namespace BadCousins.Application.Accounts;

/// <summary>PasswordHash is null when no password has been set. Never log this record: it holds the hash.</summary>
public sealed record PhotographerAccount(int Id, string Name, string? PasswordHash, bool MustChangePassword);
