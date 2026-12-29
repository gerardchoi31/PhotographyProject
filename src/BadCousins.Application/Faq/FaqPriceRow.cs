namespace BadCousins.Application.Faq;

/// <summary>
/// Prices has one entry for each photographer, in the order of FaqAnswers.Photographers. It is null when the
/// photographer does not offer the event type or has no price for it.
/// </summary>
public sealed record FaqPriceRow(string EventType, IReadOnlyList<decimal?> Prices);
