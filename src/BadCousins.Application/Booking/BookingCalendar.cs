namespace BadCousins.Application.Booking;

public sealed record BookingCalendar(
    IReadOnlyList<CalendarMonth> Months, IReadOnlyList<int> Years, bool IsRequestedMonthAvailable);
