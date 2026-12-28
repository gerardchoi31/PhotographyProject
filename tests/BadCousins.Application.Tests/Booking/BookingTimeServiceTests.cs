using BadCousins.Application.Booking;

namespace BadCousins.Application.Tests.Booking;

public sealed class BookingTimeServiceTests
{
    private readonly BookingTimeService _service = new();

    [Fact]
    public void GetTimes_offers_every_hour_from_nine_am_to_nine_pm()
    {
        var times = _service.GetTimes(null);

        Assert.Equal(Enumerable.Range(9, 13).Select(hour => new TimeOnly(hour, 0)), times.Times);
        Assert.Null(times.Selected);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(14)]
    [InlineData(21)]
    public void GetTimes_selects_the_requested_time_when_it_is_offered(int hour) =>
        Assert.Equal(new TimeOnly(hour, 0), _service.GetTimes(new TimeOnly(hour, 0)).Selected);

    [Theory]
    [InlineData(8, 0)]
    [InlineData(22, 0)]
    [InlineData(14, 30)]
    public void GetTimes_selects_nothing_when_the_requested_time_is_not_offered(int hour, int minute) =>
        Assert.Null(_service.GetTimes(new TimeOnly(hour, minute)).Selected);
}
