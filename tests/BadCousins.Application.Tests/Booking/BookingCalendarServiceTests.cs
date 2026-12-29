using System.Globalization;
using BadCousins.Application.Booking;

namespace BadCousins.Application.Tests.Booking;

public sealed class BookingCalendarServiceTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly BookingCalendarService _service;

    public BookingCalendarServiceTests() => _service = new BookingCalendarService(_time);

    [Fact]
    public void GetCalendar_shows_three_months_from_the_current_one_when_nothing_is_requested()
    {
        var calendar = _service.GetCalendar(null, null);

        Assert.Equal(["2026-06", "2026-07", "2026-08"], MonthsIn(calendar));
        Assert.Equal([2026, 2027, 2028], calendar.Years);
        Assert.True(calendar.IsRequestedMonthAvailable);
    }

    [Fact]
    public void GetCalendar_starts_from_the_requested_month()
    {
        var calendar = _service.GetCalendar(2027, 3);

        Assert.Equal(["2027-03", "2027-04", "2027-05"], MonthsIn(calendar));
        Assert.True(calendar.IsRequestedMonthAvailable);
    }

    [Theory]
    [InlineData(2027, null, "2027-06")]
    [InlineData(null, 9, "2026-09")]
    public void GetCalendar_uses_the_current_year_or_month_when_one_is_missing(
        int? year, int? month, string expected) =>
        Assert.Equal(expected, MonthsIn(_service.GetCalendar(year, month))[0]);

    [Fact]
    public void GetCalendar_continues_into_the_next_year_when_starting_in_december() =>
        Assert.Equal(["2026-12", "2027-01", "2027-02"], MonthsIn(_service.GetCalendar(2026, 12)));

    [Theory]
    [InlineData(11, new[] { "2028-11", "2028-12" })]
    [InlineData(12, new[] { "2028-12" })]
    public void GetCalendar_shows_fewer_months_when_the_last_year_ends(int month, string[] expected) =>
        Assert.Equal(expected, MonthsIn(_service.GetCalendar(2028, month)));

    [Theory]
    [InlineData(2026, 5)]
    [InlineData(2025, 12)]
    [InlineData(2029, 1)]
    [InlineData(2027, 0)]
    [InlineData(2027, 13)]
    [InlineData(-1, -1)]
    [InlineData(int.MaxValue, int.MaxValue)]
    public void GetCalendar_starts_from_the_current_month_when_the_request_is_past_or_out_of_range(
        int year, int month)
    {
        var calendar = _service.GetCalendar(year, month);

        Assert.Equal(["2026-06", "2026-07", "2026-08"], MonthsIn(calendar));
        Assert.False(calendar.IsRequestedMonthAvailable);
    }

    [Theory]
    [InlineData(2027, 28)]
    [InlineData(2028, 29)]
    public void GetCalendar_includes_the_leap_day_only_when_it_is_a_leap_year(int year, int expectedDays) =>
        Assert.Equal(expectedDays, DaysIn(_service.GetCalendar(year, 2).Months[0]).Count);

    [Theory]
    [InlineData(2026, 6, 1)] // Monday
    [InlineData(2026, 7, 3)] // Wednesday
    [InlineData(2026, 8, 6)] // Saturday
    [InlineData(2026, 11, 0)] // Sunday
    public void GetCalendar_puts_the_first_day_under_its_weekday(int year, int month, int expectedColumn)
    {
        var calendarMonth = _service.GetCalendar(year, month).Months[0];

        Assert.All(calendarMonth.Weeks, week => Assert.Equal(7, week.Count));
        Assert.All(calendarMonth.Weeks[0].Take(expectedColumn), Assert.Null);
        Assert.Equal(new DateOnly(year, month, 1), calendarMonth.Weeks[0][expectedColumn]?.Date);
    }

    [Fact]
    public void GetCalendar_marks_today_and_the_dates_before_it()
    {
        var days = _service.GetCalendar(null, null).Months.SelectMany(DaysIn).ToList();

        Assert.Equal(new DateOnly(2026, 6, 15), Assert.Single(days, day => day.IsToday).Date);
        Assert.Equal(14, days.Count(day => day.IsPast));
        Assert.All(days, day => Assert.Equal(day.Date < new DateOnly(2026, 6, 15), day.IsPast));
    }

    [Fact]
    public void GetCalendar_uses_the_local_date_when_it_differs_from_utc()
    {
        _time.UtcNow = new DateTimeOffset(2026, 12, 31, 23, 0, 0, TimeSpan.Zero);
        _time.Zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(2), "Test", "Test");

        Assert.Equal("2027-01", MonthsIn(_service.GetCalendar(null, null))[0]);
    }

    private static List<string> MonthsIn(BookingCalendar calendar) =>
        calendar.Months.Select(month => month.FirstDay.ToString("yyyy-MM", CultureInfo.InvariantCulture)).ToList();

    private static List<CalendarDay> DaysIn(CalendarMonth month) =>
        month.Weeks.SelectMany(week => week).OfType<CalendarDay>().ToList();

    private sealed class FakeTimeProvider : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
        public TimeZoneInfo Zone { get; set; } = TimeZoneInfo.Utc;

        public override TimeZoneInfo LocalTimeZone => Zone;

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
