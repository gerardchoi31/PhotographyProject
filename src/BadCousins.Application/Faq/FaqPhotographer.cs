using BadCousins.Application.Booking;

namespace BadCousins.Application.Faq;

/// <summary>Location and the event type names are as stored, so they can be blank or have spaces around them.</summary>
public sealed record FaqPhotographer(string Name, string? Location, IReadOnlyList<BookingEventType> EventTypes);
