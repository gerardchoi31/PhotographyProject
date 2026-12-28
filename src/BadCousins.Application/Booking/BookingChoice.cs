namespace BadCousins.Application.Booking;

/// <summary>What the visitor has chosen so far, not yet checked. The photographer must be one they can book.</summary>
public sealed record BookingChoice(int? PhotographerId, DateOnly? Date, TimeOnly? From, TimeOnly? To);
