namespace BadCousins.Application.Booking;

internal sealed class BookingTimeService(TimeProvider timeProvider) : IBookingTimeService
{
    private const int OpeningHour = 9;
    private const int ClosingHour = 21;

    // A booking lasts at least an hour, so it cannot start at closing time.
    public IReadOnlyList<TimeOnly> GetStartTimes() =>
        Enumerable.Range(OpeningHour, ClosingHour - OpeningHour)
            .Select(hour => new TimeOnly(hour, 0))
            .ToList();

    public TimeOnly? GetEnd(TimeOnly start, int hours)
    {
        // Not added to the TimeOnly, which starts again from zero at midnight.
        var end = start.ToTimeSpan() + TimeSpan.FromHours(hours);

        return end <= TimeSpan.FromHours(ClosingHour) ? TimeOnly.FromTimeSpan(end) : null;
    }

    public bool HasPassedToday(DateOnly date, TimeOnly time)
    {
        var now = timeProvider.GetLocalNow().DateTime;

        return date == DateOnly.FromDateTime(now) && time < TimeOnly.FromDateTime(now);
    }
}
