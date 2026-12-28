using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace BadCousins.Web.Links;

/// <summary>
/// Turns database IDs into encrypted tokens for the site's addresses, and back. A token only hides the ID:
/// whoever has the link can use it, so pages still check what the visitor may see.
/// </summary>
public sealed class LinkTokens(IDataProtectionProvider dataProtection)
{
    private const string Purpose = "BadCousins.Web.Links";

    // Encrypting an ID again gives a different token, and browsers would download every picture again at its new
    // address. Only IDs the site links to are kept, never a visitor's input, so visitors can't fill the memory.
    private readonly ConcurrentDictionary<(LinkKind Kind, int Id), string> _tokens = new();

    /// <summary>Returns the same token for an ID for as long as the site runs.</summary>
    public string Create(LinkKind kind, int id) =>
        _tokens.GetOrAdd(
            (kind, id), key => GetProtector(key.Kind).Protect(key.Id.ToString(CultureInfo.InvariantCulture)));

    /// <summary>Returns null when the token is missing, altered, of another kind or not made by this site.</summary>
    public int? Read(LinkKind kind, string? token)
    {
        if (token is null)
        {
            return null;
        }

        try
        {
            return int.Parse(GetProtector(kind).Unprotect(token), CultureInfo.InvariantCulture);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    // Each kind has its own purpose, so a picture's token can't be used as a booking's.
    private IDataProtector GetProtector(LinkKind kind) => dataProtection.CreateProtector(Purpose, kind.ToString());
}
