namespace BadCousins.Application.Accounts;

public interface IAccountService
{
    /// <summary>
    /// Returns null when the photographer cannot sign in. The reason is not given, so that nobody
    /// can find out which emails are known.
    /// </summary>
    Task<PhotographerSession?> SignInAsync(string? email, string? password, CancellationToken cancellationToken);

    /// <summary>Returns false once the password has been changed or reset since the session began.</summary>
    Task<bool> IsCurrentAsync(PhotographerSession session, CancellationToken cancellationToken);

    /// <summary>Saves the photographer's own password, or saves nothing and returns what to correct.</summary>
    Task<PasswordChangeResult> ChangePasswordAsync(
        int photographerId, PasswordChange change, CancellationToken cancellationToken);

    /// <summary>
    /// Sets a password that must be changed at the next sign-in. Returns no errors, or saves nothing
    /// and returns what to correct.
    /// </summary>
    Task<IReadOnlyList<AccountError>> SetTemporaryPasswordAsync(
        string? email, string? password, CancellationToken cancellationToken);
}
