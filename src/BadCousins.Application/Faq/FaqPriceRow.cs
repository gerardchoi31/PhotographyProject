using BadCousins.Application.Booking;

namespace BadCousins.Application.Faq;

/// <summary>
/// Offers has one entry for each photographer, in the order of FaqAnswers.Photographers: their own event type, with its
/// price and length, or null when they do not offer it.
/// </summary>
public sealed record FaqPriceRow(string EventType, IReadOnlyList<BookingEventType?> Offers);
