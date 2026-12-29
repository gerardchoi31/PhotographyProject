using BadCousins.Application.Booking;
using BadCousins.Application.Tests.Emails;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Tests.Booking;

public sealed class PhotographerBookingServiceTests
{
    private static readonly DateTime _now = new(2026, 6, 15, 4, 0, 0);
    private static readonly DateOnly _today = DateOnly.FromDateTime(_now);

    private readonly FakePhotographerBookingRepository _repository = new();
    private readonly PhotographerBookingService _service;

    public PhotographerBookingServiceTests() =>
        _service = new(
            _repository,
            new FakePhotographerContactRepository(),
            new FakePaymentCodeRepository(),
            new FakeEmailSender(),
            Options.Create(new BookingOptions { ReservationFee = 500 }),
            new FakeTimeProvider());

    [Fact]
    public async Task GetUpcoming_asks_only_for_the_given_photographer_from_today()
    {
        var bookings = await _service.GetUpcomingAsync(2, CancellationToken.None);

        Assert.Equal("Upcoming Visitor", Assert.Single(bookings).CustomerName);
        Assert.Equal(("from", 2, _today), Assert.Single(_repository.Requests));
    }

    [Fact]
    public async Task GetUpcoming_lists_bookings_waiting_for_approval_first_then_the_rest_earliest_first()
    {
        _repository.Upcoming =
        [
            CreateBooking(1, _now.AddHours(-1)),
            CreateBooking(2, _now) with { ApprovedAt = _now.AddDays(-1) },
            CreateBooking(3, _now.AddHours(1)) with { ApprovedAt = _now.AddDays(-1) },
            CreateBooking(4, _now.AddDays(3)),
            CreateBooking(5, _now.AddDays(1).AddHours(2)),
            CreateBooking(6, _now.AddDays(1)),
            CreateBooking(7, _now.AddDays(2)) with { ApprovedAt = _now.AddDays(-1) }
        ];

        Assert.Equal([6, 5, 4, 1, 2, 3, 7], await GetUpcomingIdsAsync());
    }

    [Fact]
    public async Task GetUpcoming_lists_a_booking_with_the_rest_when_it_starts_at_this_moment()
    {
        _repository.Upcoming = [CreateBooking(1, _now), CreateBooking(2, _now.AddMinutes(1))];

        Assert.Equal([2, 1], await GetUpcomingIdsAsync());
    }

    [Fact]
    public async Task GetUpcoming_keeps_the_same_order_when_bookings_start_together()
    {
        var start = _now.AddDays(1);
        var approved = CreateBooking(1, start) with { ApprovedAt = _now };
        _repository.Upcoming =
            [approved with { Id = 4 }, CreateBooking(3, start), approved, CreateBooking(2, start)];

        Assert.Equal([2, 3, 1, 4], await GetUpcomingIdsAsync());
    }

    [Fact]
    public async Task GetUpcoming_is_empty_when_there_are_no_bookings()
    {
        _repository.Upcoming = [];

        Assert.Empty(await GetUpcomingIdsAsync());
    }

    [Fact]
    public async Task GetPast_asks_only_for_the_given_photographer_before_today()
    {
        var bookings = await _service.GetPastAsync(3, CancellationToken.None);

        Assert.Equal("Past Visitor", Assert.Single(bookings).CustomerName);
        Assert.Equal(("before", 3, _today), Assert.Single(_repository.Requests));
    }

    private async Task<IEnumerable<int>> GetUpcomingIdsAsync() =>
        (await _service.GetUpcomingAsync(2, CancellationToken.None)).Select(booking => booking.Id);

    private static PhotographerBooking CreateBooking(int id, DateTime start) => new(
        id,
        DateOnly.FromDateTime(start),
        TimeOnly.FromDateTime(start),
        TimeOnly.FromDateTime(start.AddHours(1)),
        "Test Visitor",
        null,
        null,
        null,
        null,
        null,
        null);

    private sealed class FakePhotographerBookingRepository : IPhotographerBookingRepository
    {
        /// <summary>Listed as they are, or one booking on the date asked for when this is null.</summary>
        public IReadOnlyList<PhotographerBooking>? Upcoming { get; set; }

        public List<(string Kind, int PhotographerId, DateOnly Date)> Requests { get; } = [];

        public Task<IReadOnlyList<PhotographerBooking>> ListFromAsync(
            int photographerId, DateOnly date, CancellationToken cancellationToken) =>
            Upcoming is null
                ? RecordAsync("from", photographerId, date, "Upcoming Visitor")
                : Task.FromResult(Upcoming);

        public Task<IReadOnlyList<PhotographerBooking>> ListBeforeAsync(
            int photographerId, DateOnly date, CancellationToken cancellationToken) =>
            RecordAsync("before", photographerId, date, "Past Visitor");

        public Task<IReadOnlyList<PhotographerBooking>> ListCancelledAsync(
            int photographerId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<PhotographerBooking?> FindAsync(
            int photographerId, int bookingId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> CancelAsync(
            int photographerId, int bookingId, DateTime cancelledAt, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> ApproveAsync(
            int photographerId, int bookingId, DateTime approvedAt, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        private Task<IReadOnlyList<PhotographerBooking>> RecordAsync(
            string kind, int photographerId, DateOnly date, string customerName)
        {
            Requests.Add((kind, photographerId, date));
            return Task.FromResult<IReadOnlyList<PhotographerBooking>>(
                [new(1, date, new TimeOnly(9, 0), new TimeOnly(10, 0), customerName, null, null, null, null, null, null)]);
        }
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        // Late on 14 June in UTC, so the test fails if the service ignores the local time zone.
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(8), "Test", "Test");

        public override DateTimeOffset GetUtcNow() => new(_now.AddHours(-8), TimeSpan.Zero);
    }
}
