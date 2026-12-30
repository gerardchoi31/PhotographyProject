namespace BadCousins.Application.Faq;

/// <summary>
/// What the answers are built from. A list is empty when there is no data for its question. OtherEventType is the
/// name to choose for an event that is not in EventTypes, or null when no photographer offers it. ReservationFee is in
/// pesos and the same for every booking.
/// </summary>
public sealed record FaqAnswers(
    IReadOnlyList<string> EventTypes,
    string? OtherEventType,
    IReadOnlyList<FaqPriceRow> Prices,
    decimal ReservationFee,
    IReadOnlyList<string> Photographers,
    IReadOnlyList<string> Locations);
