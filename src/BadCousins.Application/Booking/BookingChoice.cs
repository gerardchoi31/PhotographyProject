namespace BadCousins.Application.Booking;

/// <summary>
/// What the visitor has chosen so far, not yet checked. The photographer must be one they can book, and the event
/// types all of that photographer's.
/// </summary>
public sealed record BookingChoice(
    int? PhotographerId, IReadOnlyList<BookingEventType> EventTypes, int? EventTypeId, DateOnly? Date, TimeOnly? From);
