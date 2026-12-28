namespace BadCousins.Application.Accounts;

/// <summary>Session replaces the photographer's old one, and is null when there are errors.</summary>
public sealed record PasswordChangeResult(PhotographerSession? Session, IReadOnlyList<AccountError> Errors);
