namespace BadCousins.Application.Booking;

/// <summary>Price is in Philippine pesos, or null when the event type has no rate. Hours is how long the event lasts.</summary>
public sealed record BookingEventType(int Id, string Name, decimal? Price, int Hours);
