using System.Globalization;
using BadCousins.Application.Booking;
using BadCousins.Application.Tests.Emails;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Tests.Booking;

public sealed class PhotographerBookingCancellationTests
{
    private const int PhotographerId = 2;
    private const int BookingId = 10;

    private static readonly DateTime _now = new(2026, 6, 15, 14, 0, 0);

    private readonly FakePhotographerBookingRepository _repository = new();
    private readonly PhotographerBookingService _service;

    public PhotographerBookingCancellationTests() =>
        _service = new(
            _repository,
            new FakePhotographerContactRepository(),
            new FakePaymentCodeRepository(),
            new FakeEmailSender(),
            Options.Create(new BookingOptions { ReservationFee = 500 }),
            new FakeTimeProvider());

    [Fact]
    public async Task Cancel_marks_the_booking_with_the_local_time_when_it_is_the_photographers_own()
    {
        _repository.Add(PhotographerId, CreateBooking(_now.AddDays(1)));

        Assert.True(await CancelAsync(PhotographerId, BookingId));

        Assert.Equal(_now, (await FindAsync()).CancelledAt);
    }

    [Theory]
    [InlineData(3, BookingId)]
    [InlineData(PhotographerId, 99)]
    public async Task Cancel_finds_nothing_when_the_booking_is_someone_elses_or_missing(int photographerId, int bookingId)
    {
        _repository.Add(PhotographerId, CreateBooking(_now.AddDays(1)));

        Assert.False(await CancelAsync(photographerId, bookingId));
        Assert.Null(await _service.FindAsync(photographerId, bookingId, CancellationToken.None));

        Assert.Null((await FindAsync()).CancelledAt);
    }

    [Theory]
    [InlineData("2026-06-14T18:00", false)]
    [InlineData("2026-06-15T09:00", false)]
    [InlineData("2026-06-15T14:00", false)]
    [InlineData("2026-06-15T14:01", true)]
    [InlineData("2026-06-16T09:00", true)]
    public async Task Cancel_changes_the_booking_only_when_it_has_not_started(string start, bool expected)
    {
        _repository.Add(PhotographerId, CreateBooking(DateTime.Parse(start, CultureInfo.InvariantCulture)));

        Assert.Equal(expected, _service.CanCancel(await FindAsync()));
        Assert.True(await CancelAsync(PhotographerId, BookingId));

        Assert.Equal(expected, (await FindAsync()).CancelledAt is not null);
    }

    [Fact]
    public async Task Cancel_keeps_the_first_time_when_the_booking_is_already_cancelled()
    {
        var first = _now.AddHours(-3);
        _repository.Add(PhotographerId, CreateBooking(_now.AddDays(1)) with { CancelledAt = first });

        Assert.False(_service.CanCancel(await FindAsync()));
        Assert.True(await CancelAsync(PhotographerId, BookingId));

        Assert.Equal(first, (await FindAsync()).CancelledAt);
    }

    [Fact]
    public async Task GetCancelled_lists_only_the_given_photographers_cancelled_bookings()
    {
        _repository.Add(PhotographerId, CreateBooking(_now.AddDays(1)) with { CancelledAt = _now });
        _repository.Add(PhotographerId, CreateBooking(_now.AddDays(1)) with { Id = 11 });
        _repository.Add(3, CreateBooking(_now.AddDays(1)) with { Id = 12, CancelledAt = _now });

        var cancelled = await _service.GetCancelledAsync(PhotographerId, CancellationToken.None);

        Assert.Equal(BookingId, Assert.Single(cancelled).Id);
    }

    private async Task<bool> CancelAsync(int photographerId, int bookingId) =>
        await _service.CancelAsync(photographerId, bookingId, CancellationToken.None) is not null;

    private async Task<PhotographerBooking> FindAsync() =>
        await _service.FindAsync(PhotographerId, BookingId, CancellationToken.None)
            ?? throw new InvalidOperationException("The booking is missing.");

    private static PhotographerBooking CreateBooking(DateTime start) => new(
        BookingId,
        DateOnly.FromDateTime(start),
        TimeOnly.FromDateTime(start),
        TimeOnly.FromDateTime(start.AddHours(1)),
        "Test Visitor",
        "visitor@example.com",
        null,
        null,
        null,
        null,
        null);

    private sealed class FakePhotographerBookingRepository : IPhotographerBookingRepository
    {
        private readonly List<(int PhotographerId, PhotographerBooking Booking)> _saved = [];

        public void Add(int photographerId, PhotographerBooking booking) => _saved.Add((photographerId, booking));

        public Task<IReadOnlyList<PhotographerBooking>> ListFromAsync(
            int photographerId, DateOnly date, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<PhotographerBooking>> ListBeforeAsync(
            int photographerId, DateOnly date, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<PhotographerBooking>> ListCancelledAsync(
            int photographerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PhotographerBooking>>(
                _saved
                    .Where(saved => saved.PhotographerId == photographerId && saved.Booking.CancelledAt is not null)
                    .Select(saved => saved.Booking)
                    .ToList());

        public Task<PhotographerBooking?> FindAsync(
            int photographerId, int bookingId, CancellationToken cancellationToken) =>
            Task.FromResult(_saved
                .Where(saved => saved.PhotographerId == photographerId && saved.Booking.Id == bookingId)
                .Select(saved => saved.Booking)
                .SingleOrDefault());

        // Overwrites any earlier time, so the test fails if the service cancels a booking twice.
        public Task<bool> CancelAsync(
            int photographerId, int bookingId, DateTime cancelledAt, CancellationToken cancellationToken)
        {
            var index = _saved.FindIndex(
                saved => saved.PhotographerId == photographerId && saved.Booking.Id == bookingId);
            _saved[index] = (photographerId, _saved[index].Booking with { CancelledAt = cancelledAt });
            return Task.FromResult(true);
        }

        public Task<bool> ApproveAsync(
            int photographerId, int bookingId, DateTime approvedAt, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        // Early morning in UTC, so the test fails if the service ignores the local time zone.
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(8), "Test", "Test");

        public override DateTimeOffset GetUtcNow() => new(_now.AddHours(-8), TimeSpan.Zero);
    }
}
