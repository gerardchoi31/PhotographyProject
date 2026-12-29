using System.Text.RegularExpressions;

namespace BadCousins.Infrastructure.Tests;

/// <summary>
/// The name of a temporary database. No other name can be held here, and creating and dropping accept only
/// this type, so neither can ever be given a real database.
/// </summary>
internal sealed partial record TestDatabaseName
{
    public const string Prefix = "BadCousinsTests_";

    public TestDatabaseName(string value)
    {
        if (!Allowed().IsMatch(value))
        {
            throw new ArgumentException($"'{value}' is not the name of a temporary test database.", nameof(value));
        }

        Value = value;
    }

    public string Value { get; }

    public static TestDatabaseName CreateNew() => new($"{Prefix}{Guid.NewGuid():N}");

    [GeneratedRegex($@"\A{Prefix}[0-9a-f]{{32}}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Allowed();
}
