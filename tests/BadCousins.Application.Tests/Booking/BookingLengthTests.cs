using System.Globalization;
using BadCousins.Application.Booking;

namespace BadCousins.Application.Tests.Booking;

public sealed class BookingLengthTests
{
    [Fact]
    public void GetHours_is_two_when_there_is_no_event_type() => Assert.Equal(2, BookingLength.GetHours(null));

    [Fact]
    public void GetHours_is_the_event_types_own_when_there_is_one() =>
        Assert.Equal(5, BookingLength.GetHours(new BookingEventType(1, "Wedding", null, 5)));

    [Theory]
    [InlineData("01:00", "1 hour")]
    [InlineData("02:00", "2 hours")]
    [InlineData("12:00", "12 hours")]
    [InlineData("01:01", "1 hour 1 minute")]
    [InlineData("02:30", "2 hours 30 minutes")]
    [InlineData("00:45", "45 minutes")]
    public void Describe_gives_the_hours_and_any_minutes(string length, string expected) =>
        Assert.Equal(expected, BookingLength.Describe(TimeSpan.Parse(length, CultureInfo.InvariantCulture)));
}
