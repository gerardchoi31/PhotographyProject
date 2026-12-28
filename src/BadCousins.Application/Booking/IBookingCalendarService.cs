namespace BadCousins.Application.Booking;

public interface IBookingCalendarService
{
    /// <summary>
    /// Returns up to three months from the requested one. A missing year or month means the current one.
    /// Starts from the current month when the requested month is past, out of range or invalid.
    /// </summary>
    BookingCalendar GetCalendar(int? year, int? month);

    /// <summary>Says whether a date is today or later and inside the years offered.</summary>
    bool IsDateAvailable(DateOnly date);
}
