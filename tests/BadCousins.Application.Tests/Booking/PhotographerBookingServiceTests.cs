using BadCousins.Application.Booking;
using BadCousins.Application.Tests.Emails;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Tests.Booking;

public sealed class PhotographerBookingServiceTests
{
    private static readonly DateOnly _today = new(2026, 6, 15);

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
    public async Task GetPast_asks_only_for_the_given_photographer_before_today()
    {
        var bookings = await _service.GetPastAsync(3, CancellationToken.None);

        Assert.Equal("Past Visitor", Assert.Single(bookings).CustomerName);
        Assert.Equal(("before", 3, _today), Assert.Single(_repository.Requests));
    }

    private sealed class FakePhotographerBookingRepository : IPhotographerBookingRepository
    {
        public List<(string Kind, int PhotographerId, DateOnly Date)> Requests { get; } = [];

        public Task<IReadOnlyList<PhotographerBooking>> ListFromAsync(
            int photographerId, DateOnly date, CancellationToken cancellationToken) =>
            RecordAsync("from", photographerId, date, "Upcoming Visitor");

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

        public override DateTimeOffset GetUtcNow() => new(2026, 6, 14, 20, 0, 0, TimeSpan.Zero);
    }
}
