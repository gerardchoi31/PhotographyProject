namespace BadCousins.Application.Booking;

internal sealed class BookingCalendarService(TimeProvider timeProvider) : IBookingCalendarService
{
    private const int MonthsShown = 2;
    private const int YearsAhead = 2;

    public BookingCalendar GetCalendar(int? year, int? month)
    {
        var today = GetToday();
        var years = Enumerable.Range(today.Year, YearsAhead + 1).ToList();

        var firstYear = year ?? today.Year;
        var firstMonth = month ?? today.Month;
        var isAvailable = years.Contains(firstYear)
            && firstMonth is >= 1 and <= 12
            && (firstYear > today.Year || firstMonth >= today.Month);

        var start = isAvailable
            ? new DateOnly(firstYear, firstMonth, 1)
            : new DateOnly(today.Year, today.Month, 1);

        var months = Enumerable.Range(0, MonthsShown)
            .Select(start.AddMonths)
            .Where(firstDay => years.Contains(firstDay.Year))
            .Select(firstDay => CreateMonth(firstDay, today))
            .ToList();

        return new BookingCalendar(months, years, isAvailable);
    }

    public bool IsDateAvailable(DateOnly date)
    {
        var today = GetToday();

        return date >= today && date.Year <= today.Year + YearsAhead;
    }

    private DateOnly GetToday() => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

    private static CalendarMonth CreateMonth(DateOnly firstDay, DateOnly today)
    {
        var nextMonth = firstDay.AddMonths(1);
        var weeks = new List<IReadOnlyList<CalendarDay?>>();

        for (var sunday = firstDay.AddDays(-(int)firstDay.DayOfWeek); sunday < nextMonth; sunday = sunday.AddDays(7))
        {
            weeks.Add(Enumerable.Range(0, 7)
                .Select(sunday.AddDays)
                .Select(date => date.Month == firstDay.Month
                    ? new CalendarDay(date, date == today, date < today)
                    : null)
                .ToList());
        }

        return new CalendarMonth(firstDay, weeks);
    }
}
