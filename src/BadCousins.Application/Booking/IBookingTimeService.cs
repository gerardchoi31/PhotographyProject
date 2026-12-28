namespace BadCousins.Application.Booking;

public interface IBookingTimeService
{
    /// <summary>
    /// Returns hourly times between 9 am and 9 pm. A requested end time is dropped unless it is after the start time.
    /// </summary>
    BookingTimes GetTimes(TimeOnly? from, TimeOnly? to);
}
