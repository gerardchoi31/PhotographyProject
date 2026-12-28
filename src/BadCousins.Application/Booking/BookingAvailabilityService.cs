namespace BadCousins.Application.Booking;

internal sealed class BookingAvailabilityService(IBookingRepository bookings, IBookingTimeService bookingTimes)
    : IBookingAvailabilityService
{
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

        var times = bookingTimes.GetTimes(choice.From, choice.To);
        var takenByDate = takenTimes.ToLookup(taken => taken.Date);
        var hoursByDate = dates.ToDictionary(
            date => date, date => GetFromHours(times, date, takenByDate[date].ToList()));

        var hoursOnDate = choice.Date is { } date ? hoursByDate.GetValueOrDefault(date) : null;
        var fromHours = hoursOnDate
            ?? times.FromTimes.Select(time => new BookingHour(time, HourState.Free)).ToList();
        var from = FreeOrNull(fromHours, times.From);
        var toHours = GetToHours(times, fromHours, from);

        return new BookingAvailability(
            hoursByDate.Where(day => IsFullyBooked(day.Value)).Select(day => day.Key).ToHashSet(),
            hoursByDate.Values.Any(HavePassed),
            fromHours,
            toHours,
            hoursOnDate is not null && hoursOnDate.Any(IsFree) ? choice.Date : null,
            from,
            FreeOrNull(toHours, times.To));
    }

    private List<BookingHour> GetFromHours(BookingTimes times, DateOnly date, List<TakenTime> takenTimes) =>
        times.FromTimes
            .Zip(times.ToTimes, (start, end) => new BookingHour(
                start,
                bookingTimes.HasPassedToday(date, start) ? HourState.Passed
                : takenTimes.Any(taken => taken.From < end && taken.To > start) ? HourState.Taken
                : HourState.Free))
            .ToList();

    // The two lists are an hour apart, so each end time closes the hour at the same position.
    private static List<BookingHour> GetToHours(BookingTimes times, List<BookingHour> fromHours, TimeOnly? from) =>
        times.ToTimes
            .Zip(fromHours, (end, hour) => new BookingHour(
                end, IsFree(hour) && !Fits(from, end, fromHours) ? HourState.DoesNotFit : hour.State))
            .ToList();

    private static bool Fits(TimeOnly? from, TimeOnly end, List<BookingHour> fromHours) =>
        from is null
        || (end > from && fromHours.Where(hour => hour.Time >= from && hour.Time < end).All(IsFree));

    private static bool IsFree(BookingHour hour) => hour.State is HourState.Free;

    private static bool HavePassed(List<BookingHour> hours) => hours.All(hour => hour.State is HourState.Passed);

    private static bool IsFullyBooked(List<BookingHour> hours) => !hours.Any(IsFree) && !HavePassed(hours);

    private static TimeOnly? FreeOrNull(List<BookingHour> hours, TimeOnly? requested) =>
        hours.Any(hour => hour.Time == requested && IsFree(hour)) ? requested : null;
}
