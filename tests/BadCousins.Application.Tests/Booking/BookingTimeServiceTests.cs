using BadCousins.Application.Booking;

namespace BadCousins.Application.Tests.Booking;

public sealed class BookingTimeServiceTests
{
    private readonly BookingTimeService _service = new(TimeProvider.System);

    [Fact]
    public void GetStartTimes_offers_hourly_times_from_nine_am_to_eight_pm() =>
        Assert.Equal(Enumerable.Range(9, 12).Select(Hour), _service.GetStartTimes());

    [Theory]
    [InlineData(14, 2, 16)]
    [InlineData(19, 2, 21)]
    [InlineData(20, 1, 21)]
    [InlineData(9, 12, 21)]
    public void GetEnd_adds_the_hours_when_the_booking_ends_by_nine_pm(int start, int hours, int expected) =>
        Assert.Equal(Hour(expected), _service.GetEnd(Hour(start), hours));

    [Theory]
    [InlineData(20, 2)]
    [InlineData(10, 12)]
    [InlineData(20, 4)]
    [InlineData(20, 12)]
    public void GetEnd_is_missing_when_the_booking_would_end_after_nine_pm(int start, int hours) =>
        Assert.Null(_service.GetEnd(Hour(start), hours));

    private static TimeOnly Hour(int hour) => new(hour, 0);
}
