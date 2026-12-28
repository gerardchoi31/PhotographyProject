namespace BadCousins.Application.Booking;

/// <summary>
/// The hours are those of the requested date, even when none is free. Date, From and To are null when nothing,
/// or something that cannot be booked, was requested.
/// </summary>
public sealed record BookingAvailability(
    IReadOnlySet<DateOnly> FullyBookedDates,
    bool HasTodayPassed,
    IReadOnlyList<BookingHour> FromHours,
    IReadOnlyList<BookingHour> ToHours,
    DateOnly? Date,
    TimeOnly? From,
    TimeOnly? To);
