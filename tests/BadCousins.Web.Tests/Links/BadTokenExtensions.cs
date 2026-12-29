using System.Globalization;
using BadCousins.Web.Links;

namespace BadCousins.Web.Tests.Links;

internal static class BadTokenExtensions
{
    public static string CreateBad(this LinkTokens links, BadToken problem, LinkKind kind, int id) => problem switch
    {
        BadToken.PlainNumber => id.ToString(CultureInfo.InvariantCulture),
        BadToken.Altered => Alter(links.Create(kind, id)),
        BadToken.WrongKind => links.Create(Enum.GetValues<LinkKind>().First(other => other != kind), id),
        _ => throw new ArgumentOutOfRangeException(nameof(problem))
    };

    // Not the last character: part of it can be padding, and changing that would leave the token the same.
    public static string Alter(string token)
    {
        var middle = token.Length / 2;
        return $"{token[..middle]}{(token[middle] == 'A' ? 'B' : 'A')}{token[(middle + 1)..]}";
    }
}
