namespace BadCousins.Application.Booking;

internal sealed class BookingTimeService : IBookingTimeService
{
    private const int FirstHour = 9;
    private const int LastHour = 21;

    public BookingTimes GetTimes(TimeOnly? requested)
    {
        var times = Enumerable.Range(FirstHour, LastHour - FirstHour + 1)
            .Select(hour => new TimeOnly(hour, 0))
            .ToList();

        return new BookingTimes(times, requested is { } time && times.Contains(time) ? time : null);
    }
}
