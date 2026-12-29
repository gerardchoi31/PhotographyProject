using System.Globalization;
using BadCousins.Application.Booking;
using BadCousins.Application.Tests.Emails;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Tests.Booking;

public sealed class PhotographerBookingApprovalTests
{
    private const int PhotographerId = 2;
    private const int BookingId = 10;

    private static readonly DateTime _now = new(2026, 6, 15, 14, 0, 0);

    private readonly FakePhotographerBookingRepository _repository = new();
    private readonly PhotographerBookingService _service;

    public PhotographerBookingApprovalTests() =>
        _service = new(
            _repository,
            new FakePhotographerContactRepository(),
            new FakePaymentCodeRepository(),
            new FakeEmailSender(),
            Options.Create(new BookingOptions { ReservationFee = 500 }),
            new FakeTimeProvider());

    [Fact]
    public async Task Approve_marks_the_booking_with_the_local_time_when_it_is_the_photographers_own()
    {
        _repository.Add(PhotographerId, CreateBooking(_now.AddDays(1)));

        Assert.True(await ApproveAsync(PhotographerId, BookingId));

        Assert.Equal(_now, (await FindAsync()).ApprovedAt);
    }

    [Theory]
    [InlineData(3, BookingId)]
    [InlineData(PhotographerId, 99)]
    public async Task Approve_finds_nothing_when_the_booking_is_someone_elses_or_missing(int photographerId, int bookingId)
    {
        _repository.Add(PhotographerId, CreateBooking(_now.AddDays(1)));

        Assert.False(await ApproveAsync(photographerId, bookingId));

        Assert.Null((await FindAsync()).ApprovedAt);
    }

    [Theory]
    [InlineData("2026-06-14T18:00", false)]
    [InlineData("2026-06-15T09:00", false)]
    [InlineData("2026-06-15T14:00", false)]
    [InlineData("2026-06-15T14:01", true)]
    [InlineData("2026-06-16T09:00", true)]
    public async Task Approve_changes_the_booking_only_when_it_has_not_started(string start, bool expected)
    {
        _repository.Add(PhotographerId, CreateBooking(DateTime.Parse(start, CultureInfo.InvariantCulture)));

        Assert.Equal(expected, _service.CanApprove(await FindAsync()));
        Assert.True(await ApproveAsync(PhotographerId, BookingId));

        Assert.Equal(expected, (await FindAsync()).ApprovedAt is not null);
    }

    [Fact]
    public async Task Approve_changes_nothing_when_the_booking_is_cancelled()
    {
        _repository.Add(PhotographerId, CreateBooking(_now.AddDays(1)) with { CancelledAt = _now.AddHours(-3) });

        Assert.False(_service.CanApprove(await FindAsync()));
        Assert.True(await ApproveAsync(PhotographerId, BookingId));

        Assert.Null((await FindAsync()).ApprovedAt);
    }

    [Fact]
    public async Task Approve_keeps_the_first_time_when_the_booking_is_already_approved()
    {
        var first = _now.AddHours(-3);
        _repository.Add(PhotographerId, CreateBooking(_now.AddDays(1)) with { ApprovedAt = first });

        Assert.False(_service.CanApprove(await FindAsync()));
        Assert.True(await ApproveAsync(PhotographerId, BookingId));

        Assert.Equal(first, (await FindAsync()).ApprovedAt);
    }

    [Fact]
    public async Task Cancel_marks_the_booking_when_it_is_approved()
    {
        _repository.Add(PhotographerId, CreateBooking(_now.AddDays(1)) with { ApprovedAt = _now.AddHours(-3) });

        Assert.True(_service.CanCancel(await FindAsync()));
        Assert.NotNull(await _service.CancelAsync(PhotographerId, BookingId, CancellationToken.None));

        Assert.Equal(_now, (await FindAsync()).CancelledAt);
    }

    private async Task<bool> ApproveAsync(int photographerId, int bookingId) =>
        await _service.ApproveAsync(photographerId, bookingId, CancellationToken.None) is not null;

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
            throw new NotSupportedException();

        public Task<PhotographerBooking?> FindAsync(
            int photographerId, int bookingId, CancellationToken cancellationToken) =>
            Task.FromResult(_saved
                .Where(saved => saved.PhotographerId == photographerId && saved.Booking.Id == bookingId)
                .Select(saved => saved.Booking)
                .SingleOrDefault());

        public Task<bool> CancelAsync(
            int photographerId, int bookingId, DateTime cancelledAt, CancellationToken cancellationToken) =>
            UpdateAsync(photographerId, bookingId, booking => booking with { CancelledAt = cancelledAt });

        // Overwrites any earlier time, so the test fails if the service approves a booking twice.
        public Task<bool> ApproveAsync(
            int photographerId, int bookingId, DateTime approvedAt, CancellationToken cancellationToken) =>
            UpdateAsync(photographerId, bookingId, booking => booking with { ApprovedAt = approvedAt });

        private Task<bool> UpdateAsync(
            int photographerId, int bookingId, Func<PhotographerBooking, PhotographerBooking> update)
        {
            var index = _saved.FindIndex(
                saved => saved.PhotographerId == photographerId && saved.Booking.Id == bookingId);
            _saved[index] = (photographerId, update(_saved[index].Booking));
            return Task.FromResult(true);
        }
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        // Early morning in UTC, so the test fails if the service ignores the local time zone.
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(8), "Test", "Test");

        public override DateTimeOffset GetUtcNow() => new(_now.AddHours(-8), TimeSpan.Zero);
    }
}
