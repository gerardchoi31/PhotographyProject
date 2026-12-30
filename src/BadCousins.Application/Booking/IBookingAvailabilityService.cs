namespace BadCousins.Application.Booking;

public interface IBookingAvailabilityService
{
    /// <summary>
    /// Says which of the calendar's dates have no hour that a booking for the chosen event type can start at, and
    /// which hours of the chosen date it can. Until an event type is chosen, the photographer's shortest one counts.
    /// Without a photographer, or a date in the calendar, nothing is taken.
    /// </summary>
    Task<BookingAvailability> GetAvailabilityAsync(
        BookingCalendar calendar, BookingChoice choice, CancellationToken cancellationToken);
}
