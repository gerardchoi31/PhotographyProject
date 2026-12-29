using System.Text.RegularExpressions;

namespace BadCousins.Infrastructure.Tests;

/// <summary>
/// Reads create_tables.sql, which starts by switching to the real database. That one batch is removed, and
/// nothing is returned if anything left could reach a real database.
/// </summary>
internal static partial class SchemaScript
{
    public static IReadOnlyList<string> Load() =>
        Prepare(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "create_tables.sql")));

    public static IReadOnlyList<string> Prepare(string script)
    {
        var batches = BatchEnd().Split(script).Where(batch => !string.IsNullOrWhiteSpace(batch)).ToList();

        if (batches.Count > 0 && SwitchToRealDatabase().IsMatch(batches[0]))
        {
            batches.RemoveAt(0);
        }

        if (batches.Count == 0)
        {
            throw new InvalidOperationException("The schema script has nothing to run.");
        }

        if (batches.Any(batch => Unsafe().IsMatch(batch)))
        {
            throw new InvalidOperationException(
                "The schema script was not run: it still has the word USE, even if only in a comment, or the name of a real database.");
        }

        return batches;
    }

    [GeneratedRegex(@"^[ \t]*GO[ \t]*\r?$", RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BatchEnd();

    [GeneratedRegex(@"\A\s*USE\s+Photography_Project\s*;?\s*\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SwitchToRealDatabase();

    [GeneratedRegex(@"\bUSE\b|Photography_Project|Gec_Practice", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Unsafe();
}
