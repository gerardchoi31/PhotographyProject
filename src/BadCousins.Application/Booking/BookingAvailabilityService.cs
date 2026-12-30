namespace BadCousins.Application.Booking;

internal sealed class BookingAvailabilityService(IBookingRepository bookings, IBookingTimeService bookingTimes)
    : IBookingAvailabilityService
{
    private const int ShortestHours = 1;

    public async Task<BookingAvailability> GetAvailabilityAsync(
        BookingCalendar calendar, BookingChoice choice, CancellationToken cancellationToken)
    {
        var dates = calendar.Months
            .SelectMany(month => month.Weeks)
            .SelectMany(week => week)
            .OfType<CalendarDay>()
            .Where(day => !day.IsPast)
            .Select(day => day.Date)
            .ToList();

        IReadOnlyList<TakenTime> takenTimes = choice.PhotographerId is { } photographerId
            ? await bookings.ListTakenTimesAsync(photographerId, dates[0], dates[^1], cancellationToken)
            : [];

        var length = GetLength(choice);
        var takenByDate = takenTimes.ToLookup(taken => taken.Date);
        var hoursByDate = dates.ToDictionary(
            date => date, date => GetStartHours(date, length, takenByDate[date].ToList()));

        var hoursOnDate = choice.Date is { } date ? hoursByDate.GetValueOrDefault(date) : null;
        var startHours = hoursOnDate ?? GetStartHours(null, length, []);

        return new BookingAvailability(
            hoursByDate.Where(day => IsFullyBooked(day.Value)).Select(day => day.Key).ToHashSet(),
            hoursByDate.Values.Any(HavePassed),
            startHours,
            hoursOnDate is not null && hoursOnDate.Any(IsFree) ? choice.Date : null,
            startHours.Any(hour => hour.Time == choice.From && IsFree(hour)) ? choice.From : null);
    }

    // Until the length is known, only the hours that suit none of the possible ones are crossed out.
    private static int GetLength(BookingChoice choice)
    {
        if (choice.PhotographerId is null)
        {
            return ShortestHours;
        }

        var chosen = choice.EventTypes.SingleOrDefault(eventType => eventType.Id == choice.EventTypeId);

        return chosen is null && choice.EventTypes.Count > 0
            ? choice.EventTypes.Min(eventType => eventType.Hours)
            : BookingLength.GetHours(chosen);
    }

    private List<BookingHour> GetStartHours(DateOnly? date, int length, List<TakenTime> takenTimes) =>
        bookingTimes.GetStartTimes()
            .Select(start => new BookingHour(start, GetState(date, start, length, takenTimes)))
            .ToList();

    private HourState GetState(DateOnly? date, TimeOnly start, int length, List<TakenTime> takenTimes) =>
        date is { } day && bookingTimes.HasPassedToday(day, start) ? HourState.Passed
        : bookingTimes.GetEnd(start, length) is not { } end ? HourState.EndsTooLate
        : takenTimes.Any(taken => taken.Overlaps(start, end)) ? HourState.Taken
        : HourState.Free;

    private static bool IsFree(BookingHour hour) => hour.State is HourState.Free;

    // Every length fits a whole day, so only today can have no hour left that is early enough.
    private static bool HavePassed(List<BookingHour> hours) =>
        hours.All(hour => hour.State is HourState.Passed or HourState.EndsTooLate);

    private static bool IsFullyBooked(List<BookingHour> hours) => !hours.Any(IsFree) && !HavePassed(hours);
}
