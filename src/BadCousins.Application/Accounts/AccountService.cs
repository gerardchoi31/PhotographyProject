using System.Security.Cryptography;
using System.Text;

namespace BadCousins.Application.Accounts;

internal sealed class AccountService(IAccountRepository accounts, IPasswordHasher hasher) : IAccountService
{
    public async Task<PhotographerSession?> SignInAsync(
        string? email, string? password, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email) || password is null or { Length: > PasswordRules.MaxLength })
        {
            return null;
        }

        var account = await accounts.FindByEmailAsync(email.Trim(), cancellationToken);

        // Checked even when there is no account or password, so every refusal takes about as long.
        var isMatch = hasher.Verify(account?.PasswordHash, password);

        return isMatch && account is { PasswordHash: { } hash }
            ? CreateSession(account, hash, account.MustChangePassword)
            : null;
    }

    public async Task<bool> IsCurrentAsync(PhotographerSession session, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByIdAsync(session.PhotographerId, cancellationToken);

        return account is { PasswordHash: { } hash }
            && CreateStamp(hash) == session.Stamp
            && account.MustChangePassword == session.MustChangePassword;
    }

    public async Task<PasswordChangeResult> ChangePasswordAsync(
        int photographerId, PasswordChange change, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByIdAsync(photographerId, cancellationToken);

        var errors = new List<AccountError>();
        CheckCurrentPassword(account, change, errors);
        CheckNewPassword(change, errors);

        if (account is null || errors.Count > 0)
        {
            return new(null, errors);
        }

        var hash = hasher.Hash(change.NewPassword!);
        await accounts.SavePasswordAsync(account.Id, hash, mustChangePassword: false, cancellationToken);

        return new(CreateSession(account, hash, mustChangePassword: false), []);
    }

    public async Task<IReadOnlyList<AccountError>> SetTemporaryPasswordAsync(
        string? email, string? password, CancellationToken cancellationToken)
    {
        if (PasswordRules.Check(password) is { } problem)
        {
            return [new(nameof(password), problem)];
        }

        var account = string.IsNullOrWhiteSpace(email)
            ? null
            : await accounts.FindByEmailAsync(email.Trim(), cancellationToken);
        if (account is null)
        {
            return [new(nameof(email), "No photographer has that email address.")];
        }

        await accounts.SavePasswordAsync(
            account.Id, hasher.Hash(password!), mustChangePassword: true, cancellationToken);
        return [];
    }

    private void CheckCurrentPassword(PhotographerAccount? account, PasswordChange change, List<AccountError> errors)
    {
        if (string.IsNullOrEmpty(change.CurrentPassword))
        {
            errors.Add(new(nameof(PasswordChange.CurrentPassword), "Enter your current password."));
        }
        else if (change.CurrentPassword.Length > PasswordRules.MaxLength
            || !hasher.Verify(account?.PasswordHash, change.CurrentPassword))
        {
            errors.Add(new(nameof(PasswordChange.CurrentPassword), "That isn’t your current password."));
        }
    }

    private static void CheckNewPassword(PasswordChange change, List<AccountError> errors)
    {
        if (PasswordRules.Check(change.NewPassword) is { } problem)
        {
            errors.Add(new(nameof(PasswordChange.NewPassword), problem));
        }
        else if (change.NewPassword == change.CurrentPassword)
        {
            errors.Add(new(
                nameof(PasswordChange.NewPassword), "The new password must be different from your current one."));
        }
        else if (change.NewPassword != change.ConfirmPassword)
        {
            errors.Add(new(nameof(PasswordChange.ConfirmPassword), "The two new passwords don’t match."));
        }
    }

    private static PhotographerSession CreateSession(
        PhotographerAccount account, string hash, bool mustChangePassword) =>
        new(account.Id, account.Name, CreateStamp(hash), mustChangePassword);

    // Hashed again so that the session never carries the stored password hash itself.
    private static string CreateStamp(string hash) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hash)));
}
