namespace BadCousins.Application.Booking;

/// <summary>From and To are null when nothing, or a time that cannot be used, was requested.</summary>
public sealed record BookingTimes(
    IReadOnlyList<TimeOnly> FromTimes, IReadOnlyList<TimeOnly> ToTimes, TimeOnly? From, TimeOnly? To);
