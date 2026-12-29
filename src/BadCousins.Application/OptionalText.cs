namespace BadCousins.Application;

internal static class OptionalText
{
    /// <summary>Returns the text without spaces around it, or null when there is nothing else.</summary>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
