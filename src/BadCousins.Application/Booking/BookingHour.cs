namespace BadCousins.Application.Booking;

/// <summary>A time that starts or ends an hour, and whether it can be chosen. Only a free one can.</summary>
public sealed record BookingHour(TimeOnly Time, HourState State);
