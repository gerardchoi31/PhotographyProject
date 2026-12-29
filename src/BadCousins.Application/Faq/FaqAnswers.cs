namespace BadCousins.Application.Faq;

/// <summary>
/// What the answers are built from. A list is empty when there is no data for its question. OtherEventType is the
/// name to choose for an event that is not in EventTypes, or null when no photographer offers it.
/// </summary>
public sealed record FaqAnswers(
    IReadOnlyList<string> EventTypes,
    string? OtherEventType,
    IReadOnlyList<FaqPriceRow> Prices,
    IReadOnlyList<string> Photographers,
    IReadOnlyList<string> Locations);
