namespace BadCousins.Application.Booking;

/// <summary>
/// A booking as its photographer sees it, with the customer's contact details. Price is what the event type cost
/// when it was booked, or null when none was recorded.
/// </summary>
public sealed record PhotographerBooking(
    int Id,
    DateOnly Date,
    TimeOnly From,
    TimeOnly To,
    string CustomerName,
    string? CustomerEmail,
    string? CustomerPhone,
    DateTime? CancelledAt,
    DateTime? ApprovedAt,
    string? EventType,
    decimal? Price);
