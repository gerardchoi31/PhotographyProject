namespace BadCousins.Application.Booking;

internal sealed class BookingTimeService(TimeProvider timeProvider) : IBookingTimeService
{
    private const int OpeningHour = 9;
    private const int ClosingHour = 21;

    public BookingTimes GetTimes(TimeOnly? from, TimeOnly? to)
    {
        var hours = Enumerable.Range(OpeningHour, ClosingHour - OpeningHour + 1)
            .Select(hour => new TimeOnly(hour, 0))
            .ToList();

        // A booking lasts at least an hour, so it cannot start at closing time or end at opening time.
        var fromTimes = hours.SkipLast(1).ToList();
        var toTimes = hours.Skip(1).ToList();

        var selectedFrom = Offered(fromTimes, from);
        var selectedTo = Offered(toTimes, to);

        return new BookingTimes(fromTimes, toTimes, selectedFrom, selectedTo <= selectedFrom ? null : selectedTo);
    }

    public bool HasPassedToday(DateOnly date, TimeOnly time)
    {
        var now = timeProvider.GetLocalNow().DateTime;

        return date == DateOnly.FromDateTime(now) && time < TimeOnly.FromDateTime(now);
    }

    private static TimeOnly? Offered(List<TimeOnly> times, TimeOnly? requested) =>
        requested is { } time && times.Contains(time) ? time : null;
}
