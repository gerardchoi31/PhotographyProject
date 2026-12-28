using System.Security.Cryptography;
using BadCousins.Application.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BadCousins.Infrastructure.Security;

/// <summary>Uses ASP.NET Core Identity's hasher: PBKDF2 with a random salt, stored in the hash.</summary>
internal sealed class PasswordHasher : IPasswordHasher
{
    // The framework's hasher passes the user to subclasses but does not use it.
    private static readonly object _user = new();

    // Above the framework's default, following OWASP's advice for PBKDF2 with SHA-512.
    private readonly PasswordHasher<object> _hasher =
        new(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));

    private readonly string _unmatchedHash;

    public PasswordHasher() => _unmatchedHash = Hash(RandomNumberGenerator.GetHexString(64));

    public string Hash(string password) => _hasher.HashPassword(_user, password);

    public bool Verify(string? hash, string password)
    {
        var result = _hasher.VerifyHashedPassword(_user, hash ?? _unmatchedHash, password);

        return hash is not null && result != PasswordVerificationResult.Failed;
    }
}
