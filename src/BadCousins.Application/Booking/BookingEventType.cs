namespace BadCousins.Application.Booking;

/// <summary>Price is in Philippine pesos, or null when the event type has no rate.</summary>
public sealed record BookingEventType(int Id, string Name, decimal? Price);
