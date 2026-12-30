namespace BadCousins.Application.Booking;

/// <summary>
/// When a photographer is booked, without the rest that <see cref="BookingOverlap"/> adds. It says nothing else about
/// the booking, because every visitor can see it.
/// </summary>
public sealed record TakenTime(DateOnly Date, TimeOnly From, TimeOnly To);
