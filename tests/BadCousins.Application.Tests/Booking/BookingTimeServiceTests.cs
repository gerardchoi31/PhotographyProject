using BadCousins.Application.Booking;

namespace BadCousins.Application.Tests.Booking;

public sealed class BookingTimeServiceTests
{
    private readonly BookingTimeService _service = new(TimeProvider.System);

    [Fact]
    public void GetTimes_offers_hourly_times_between_nine_am_and_nine_pm()
    {
        var times = _service.GetTimes(null, null);

        Assert.Equal(Enumerable.Range(9, 12).Select(Hour), times.FromTimes);
        Assert.Equal(Enumerable.Range(10, 12).Select(Hour), times.ToTimes);
        Assert.Null(times.From);
        Assert.Null(times.To);
    }

    [Theory]
    [InlineData(9, 21)]
    [InlineData(9, 10)]
    [InlineData(20, 21)]
    public void GetTimes_selects_the_requested_range_when_it_is_offered(int from, int to)
    {
        var times = _service.GetTimes(Hour(from), Hour(to));

        Assert.Equal(Hour(from), times.From);
        Assert.Equal(Hour(to), times.To);
    }

    [Theory]
    [InlineData(14, 14)]
    [InlineData(14, 11)]
    public void GetTimes_drops_the_end_time_when_it_is_not_after_the_start_time(int from, int to)
    {
        var times = _service.GetTimes(Hour(from), Hour(to));

        Assert.Equal(Hour(from), times.From);
        Assert.Null(times.To);
    }

    [Fact]
    public void GetTimes_keeps_one_time_when_the_other_is_missing()
    {
        Assert.Equal(Hour(14), _service.GetTimes(Hour(14), null).From);
        Assert.Equal(Hour(14), _service.GetTimes(null, Hour(14)).To);
    }

    [Theory]
    [InlineData("08:00", "22:00")]
    [InlineData("21:00", "09:00")]
    [InlineData("14:30", "15:30")]
    public void GetTimes_selects_nothing_when_the_requested_times_are_not_offered(string from, string to)
    {
        var times = _service.GetTimes(TimeOnly.Parse(from), TimeOnly.Parse(to));

        Assert.Null(times.From);
        Assert.Null(times.To);
    }

    private static TimeOnly Hour(int hour) => new(hour, 0);
}
