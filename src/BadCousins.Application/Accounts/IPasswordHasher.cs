namespace BadCousins.Application.Accounts;

public interface IPasswordHasher
{
    /// <summary>Returns a different hash each time, even for the same password.</summary>
    string Hash(string password);

    /// <summary>A null hash never matches, but takes as long to check as a real one.</summary>
    bool Verify(string? hash, string password);
}
