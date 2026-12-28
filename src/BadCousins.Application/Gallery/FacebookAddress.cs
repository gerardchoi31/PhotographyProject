namespace BadCousins.Application.Gallery;

/// <summary>Accepts only https addresses on facebook.com, so stored text can never become a harmful link.</summary>
internal static class FacebookAddress
{
    private const string Host = "facebook.com";

    public static Uri? Parse(string? address) =>
        Uri.TryCreate(address?.Trim(), UriKind.Absolute, out var url)
        && url.Scheme == Uri.UriSchemeHttps
        && (url.Host == Host || url.Host.EndsWith("." + Host, StringComparison.Ordinal))
            ? url
            : null;
}
