using System.Globalization;
using System.Security.Claims;
using BadCousins.Application.Accounts;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace BadCousins.Web.Authentication;

/// <summary>Turns a session into the claims kept in the sign-in cookie, and back.</summary>
internal static class PhotographerIdentity
{
    public const string MustChangePasswordClaim = "MustChangePassword";

    private const string StampClaim = "Stamp";

    public static ClaimsPrincipal ToPrincipal(this PhotographerSession session) =>
        new(new ClaimsIdentity(
            [
                new(ClaimTypes.NameIdentifier, session.PhotographerId.ToString(CultureInfo.InvariantCulture)),
                new(ClaimTypes.Name, session.Name),
                new(StampClaim, session.Stamp),
                new(MustChangePasswordClaim, session.MustChangePassword.ToString())
            ],
            CookieAuthenticationDefaults.AuthenticationScheme));

    public static PhotographerSession ToSession(this ClaimsPrincipal user) =>
        new(user.GetPhotographerId(), user.Get(ClaimTypes.Name), user.Get(StampClaim), user.MustChangePassword());

    public static int GetPhotographerId(this ClaimsPrincipal user) =>
        int.Parse(user.Get(ClaimTypes.NameIdentifier), CultureInfo.InvariantCulture);

    public static bool MustChangePassword(this ClaimsPrincipal user) =>
        bool.Parse(user.Get(MustChangePasswordClaim));

    private static string Get(this ClaimsPrincipal user, string claimType) =>
        user.FindFirstValue(claimType)
            ?? throw new InvalidOperationException($"The signed-in user has no '{claimType}' claim.");
}
