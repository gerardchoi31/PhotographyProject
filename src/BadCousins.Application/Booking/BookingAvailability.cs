namespace BadCousins.Application.Booking;

/// <summary>
/// The start hours are those of the requested date, even when none is free. Date and From are null when nothing,
/// or something that cannot be booked, was requested.
/// </summary>
public sealed record BookingAvailability(
    IReadOnlySet<DateOnly> FullyBookedDates,
    bool HasTodayPassed,
    IReadOnlyList<BookingHour> StartHours,
    DateOnly? Date,
    TimeOnly? From);
