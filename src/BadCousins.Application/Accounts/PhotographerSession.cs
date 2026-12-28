namespace BadCousins.Application.Accounts;

/// <summary>
/// Who is signed in. Stamp changes whenever a password is set, which ends the sessions that hold an older one.
/// </summary>
public sealed record PhotographerSession(int PhotographerId, string Name, string Stamp, bool MustChangePassword);
