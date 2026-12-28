namespace BadCousins.Application.Booking;

/// <summary>Selected is null when no time, or one that is not offered, was requested.</summary>
public sealed record BookingTimes(IReadOnlyList<TimeOnly> Times, TimeOnly? Selected);
