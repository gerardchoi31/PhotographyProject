using System.Net;
using BadCousins.Web.Limits;

namespace BadCousins.Web.Tests.Limits;

public sealed class BookingLimitTests
{
    private static readonly IPAddress _address = IPAddress.Parse("192.0.2.1");

    private readonly MovingTimeProvider _time = new();
    private readonly BookingLimit _limit;

    public BookingLimitTests() => _limit = new(_time);

    [Fact]
    public void Take_is_refused_only_after_the_last_place()
    {
        TakeAll(_address);

        Assert.False(_limit.TryTake(_address));
    }

    [Fact]
    public void Take_counts_each_address_separately()
    {
        TakeAll(_address);

        Assert.True(_limit.TryTake(IPAddress.Parse("192.0.2.2")));
    }

    [Theory]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:2:ffff::9", false)]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:3::1", true)]
    [InlineData("192.0.2.1", "::ffff:192.0.2.1", false)]
    public void Take_counts_addresses_of_one_customer_together(string first, string second, bool expected)
    {
        TakeAll(IPAddress.Parse(first));

        Assert.Equal(expected, _limit.TryTake(IPAddress.Parse(second)));
    }

    [Fact]
    public void Take_counts_requests_together_when_their_address_is_unknown()
    {
        TakeAll(null);

        Assert.False(_limit.TryTake(null));
    }

    [Fact]
    public void Take_is_allowed_again_as_each_place_expires()
    {
        Assert.True(_limit.TryTake(_address));
        _time.Now += TimeSpan.FromHours(1);
        for (var i = 1; i < BookingLimit.Bookings; i++)
        {
            Assert.True(_limit.TryTake(_address));
        }

        _time.Now += BookingLimit.Window - TimeSpan.FromHours(1) - TimeSpan.FromTicks(1);
        Assert.False(_limit.TryTake(_address));

        _time.Now += TimeSpan.FromTicks(1);
        Assert.True(_limit.TryTake(_address));
        Assert.False(_limit.TryTake(_address));
    }

    [Fact]
    public void GiveBack_frees_one_place()
    {
        TakeAll(_address);

        _limit.GiveBack(_address);

        Assert.True(_limit.TryTake(_address));
        Assert.False(_limit.TryTake(_address));
    }

    [Fact]
    public void Take_never_passes_the_limit_when_requests_come_together()
    {
        var taken = 0;

        Parallel.For(0, 1000, _ =>
        {
            if (_limit.TryTake(_address))
            {
                Interlocked.Increment(ref taken);
            }
        });

        Assert.Equal(BookingLimit.Bookings, taken);
    }

    private void TakeAll(IPAddress? address)
    {
        for (var i = 0; i < BookingLimit.Bookings; i++)
        {
            Assert.True(_limit.TryTake(address));
        }
    }

    private sealed class MovingTimeProvider : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 6, 15, 6, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
