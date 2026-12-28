namespace BadCousins.Application.Booking;

public interface IBookingAvailabilityService
{
    /// <summary>
    /// Says which of the calendar's dates have no free hour, and which hours of the chosen date are free.
    /// Without a photographer nothing is taken, and without a date in the calendar every hour is free.
    /// </summary>
    Task<BookingAvailability> GetAvailabilityAsync(
        BookingCalendar calendar, BookingChoice choice, CancellationToken cancellationToken);
}
