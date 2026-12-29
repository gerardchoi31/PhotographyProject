namespace BadCousins.Web.Display;

internal static class Sentence
{
    /// <summary>Joins the values in English, such as "A, B and C".</summary>
    public static string Join(IReadOnlyList<string> values) =>
        values.Count > 1
            ? $"{string.Join(", ", values.SkipLast(1))} and {values[^1]}"
            : string.Concat(values);
}
