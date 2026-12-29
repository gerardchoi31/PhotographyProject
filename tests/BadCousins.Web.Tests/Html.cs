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

    /// <summary>Returns the text of each option in the page's selector with this ID, in order.</summary>
    public static IReadOnlyList<string> GetOptions(string page, string selectorId) =>
        OptionPattern().Matches(GetSelector(page, selectorId)).Select(match => match.Groups[1].Value).ToList();

    /// <summary>Fails the test unless the page has exactly one selector with this ID.</summary>
    public static string GetSelector(string page, string selectorId) =>
        Assert.Single(SelectorPattern().Matches(page), match => match.Groups[1].Value == selectorId).Value;

    /// <summary>Returns the HTML of each row in the body of the page's only table, in order.</summary>
    public static IReadOnlyList<string> GetRows(string page) =>
        RowPattern().Matches(Assert.Single(TableBodyPattern().Matches(page)).Value).Select(match => match.Value).ToList();

    [GeneratedRegex("<tbody>.*?</tbody>", RegexOptions.Singleline)]
    private static partial Regex TableBodyPattern();

    [GeneratedRegex("<tr>.*?</tr>", RegexOptions.Singleline)]
    private static partial Regex RowPattern();

    [GeneratedRegex("<select id=\"([^\"]*)\".*?</select>", RegexOptions.Singleline)]
    private static partial Regex SelectorPattern();

    [GeneratedRegex("<option[^>]*>([^<]*)</option>")]
    private static partial Regex OptionPattern();

    [GeneratedRegex($"name=\"{AntiforgeryField}\"[^>]* value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryPattern();

    [GeneratedRegex("<form [^>]*action=\"([^\"]*)\"")]
    private static partial Regex FormPattern();

    [GeneratedRegex(" (?:href|src|action|formaction)=\"([^\"]*)\"")]
    private static partial Regex AddressPattern();
}
