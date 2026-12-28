namespace BadCousins.Application.Booking;

public interface IBookingTimeService
{
    /// <summary>Returns every hour from 9 am to 9 pm, both included.</summary>
    BookingTimes GetTimes(TimeOnly? requested);
}
