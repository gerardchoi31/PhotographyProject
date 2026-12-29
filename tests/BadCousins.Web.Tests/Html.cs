using System.Text.RegularExpressions;

namespace BadCousins.Web.Tests;

/// <summary>Finds the few things the tests need in a page.</summary>
internal static partial class Html
{
    public const string AntiforgeryField = "__RequestVerificationToken";

    public static string GetAntiforgeryToken(string page) =>
        AntiforgeryPattern().Match(page) is { Success: true } match
            ? match.Groups[1].Value
            : throw new InvalidOperationException("The page has no antiforgery token.");

    /// <summary>Lists every address the page links to, loads or posts to.</summary>
    public static IReadOnlyList<string> GetAddresses(string page) =>
        AddressPattern().Matches(page).Select(match => match.Groups[1].Value).ToList();

    /// <summary>Fails the test unless exactly one address matches, however often the page uses it.</summary>
    public static string GetAddress(string page, Predicate<string> isWanted) =>
        Assert.Single(GetAddresses(page).Distinct(), isWanted);

    /// <summary>Returns where the page's only form posts to.</summary>
    public static string GetFormAddress(string page) =>
        Assert.Single(FormPattern().Matches(page)).Groups[1].Value;

    [GeneratedRegex($"name=\"{AntiforgeryField}\"[^>]* value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryPattern();

    [GeneratedRegex("<form [^>]*action=\"([^\"]*)\"")]
    private static partial Regex FormPattern();

    [GeneratedRegex(" (?:href|src|action|formaction)=\"([^\"]*)\"")]
    private static partial Regex AddressPattern();
}
