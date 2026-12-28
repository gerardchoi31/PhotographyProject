using BadCousins.Application.Booking;
using BadCousins.Application.Tests.Emails;

namespace BadCousins.Application.Tests.Booking;

public sealed class PhotographerBookingEmailTests
{
    private const int PhotographerId = 2;
    private const int BookingId = 10;

    private static readonly DateTime _now = new(2026, 6, 15, 14, 0, 0);

    private readonly FakePhotographerBookingRepository _repository = new();
    private readonly FakeEmailSender _emails = new();
    private readonly PhotographerBookingService _service;

    public PhotographerBookingEmailTests() => _service = new(_repository, _emails, new FakeTimeProvider());

    [Fact]
    public async Task Approve_sends_one_approval_email_when_the_booking_changes()
    {
        Assert.Equal(BookingEmailResult.Sent, await ApproveAsync());

        var email = Assert.Single(_emails.Sent);
        Assert.Equal("visitor@example.com", email.To);
        Assert.Equal("photographer@example.com", email.ReplyTo);
        Assert.Equal("Your booking on Saturday 20 June 2026 is approved", email.Subject);
        Assert.Equal(
            """
            Hello Zoë Visitor,

            Good news! Your booking is approved.

            Date: Saturday 20 June 2026
            Time: 2:00 PM to 4:30 PM
            Photographer: Test Photographer

            If you have any questions, reply to this email or contact your photographer:

            Test Photographer
            Email: photographer@example.com
            Phone: 555 0100

            Thank you,
            Bad Cousins Photography
            """.ReplaceLineEndings("\r\n"),
            email.Body);
    }

    [Fact]
    public async Task Cancel_sends_one_cancellation_email_when_the_booking_changes()
    {
        Assert.Equal(BookingEmailResult.Sent, await CancelAsync());

        var email = Assert.Single(_emails.Sent);
        Assert.Equal("visitor@example.com", email.To);
        Assert.Equal("photographer@example.com", email.ReplyTo);
        Assert.Equal("Your booking on Saturday 20 June 2026 is cancelled", email.Subject);
        Assert.Equal(
            """
            Hello Zoë Visitor,

            We’re sorry, but your booking is cancelled.

            Date: Saturday 20 June 2026
            Time: 2:00 PM to 4:30 PM
            Photographer: Test Photographer

            If you have any questions or would like to book again, reply to this email or contact your photographer:

            Test Photographer
            Email: photographer@example.com
            Phone: 555 0100

            Thank you,
            Bad Cousins Photography
            """.ReplaceLineEndings("\r\n"),
            email.Body);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public async Task Emails_leave_out_the_phone_when_the_photographer_has_none(string? phone)
    {
        _repository.Photographer = _repository.Photographer with { Phone = phone };

        await ApproveAsync();

        Assert.DoesNotContain("Phone:", Assert.Single(_emails.Sent).Body);
    }

    [Fact]
    public async Task Emails_keep_a_name_on_one_line_when_it_contains_line_breaks()
    {
        _repository.Booking = _repository.Booking with { CustomerName = "Test\r\nBcc: other@example.com\u2028Visitor" };

        await ApproveAsync();

        var email = Assert.Single(_emails.Sent);
        Assert.StartsWith("Hello Test  Bcc: other@example.com Visitor,\r\n", email.Body);
        Assert.Equal("Your booking on Saturday 20 June 2026 is approved", email.Subject);
    }

    [Fact]
    public async Task Emails_are_sent_only_after_the_booking_has_changed()
    {
        var wasApproved = false;
        var wasCancelled = false;

        _emails.OnSend = _ => wasApproved = _repository.Booking.ApprovedAt is not null;
        await ApproveAsync();
        _emails.OnSend = _ => wasCancelled = _repository.Booking.CancelledAt is not null;
        await CancelAsync();

        Assert.True(wasApproved);
        Assert.True(wasCancelled);
    }

    [Fact]
    public async Task Emails_are_still_sent_when_the_browser_disconnects_during_the_change()
    {
        using var browser = new CancellationTokenSource();
        _repository.OnUpdate = browser.Cancel;
        _emails.OnSend = token => token.ThrowIfCancellationRequested();

        Assert.Equal(
            BookingEmailResult.Sent, await _service.ApproveAsync(PhotographerId, BookingId, browser.Token));
    }

    [Fact]
    public async Task Repeating_a_change_sends_nothing_more()
    {
        await ApproveAsync();
        Assert.Equal(BookingEmailResult.NothingChanged, await ApproveAsync());
        Assert.Single(_emails.Sent);

        await CancelAsync();
        Assert.Equal(BookingEmailResult.NothingChanged, await CancelAsync());
        Assert.Equal(BookingEmailResult.NothingChanged, await ApproveAsync());
        Assert.Equal(2, _emails.Sent.Count);
    }

    [Fact]
    public async Task Nothing_is_sent_when_the_booking_has_started()
    {
        _repository.Booking = _repository.Booking with
        {
            Date = DateOnly.FromDateTime(_now),
            From = TimeOnly.FromDateTime(_now)
        };

        Assert.Equal(BookingEmailResult.NothingChanged, await ApproveAsync());
        Assert.Equal(BookingEmailResult.NothingChanged, await CancelAsync());
        Assert.Empty(_emails.Sent);
    }

    [Fact]
    public async Task Nothing_is_sent_when_another_request_changes_the_booking_first()
    {
        _repository.IsLosingRace = true;

        Assert.Equal(BookingEmailResult.NothingChanged, await ApproveAsync());
        Assert.Equal(BookingEmailResult.NothingChanged, await CancelAsync());
        Assert.Empty(_emails.Sent);
    }

    [Theory]
    [InlineData(3, BookingId)]
    [InlineData(PhotographerId, 99)]
    public async Task Nothing_is_sent_when_the_booking_is_someone_elses_or_missing(int photographerId, int bookingId)
    {
        Assert.Null(await _service.ApproveAsync(photographerId, bookingId, CancellationToken.None));
        Assert.Null(await _service.CancelAsync(photographerId, bookingId, CancellationToken.None));
        Assert.Empty(_emails.Sent);
    }

    [Theory]
    [InlineData(null, BookingEmailResult.NoAddress)]
    [InlineData(" ", BookingEmailResult.NoAddress)]
    [InlineData("visitor", BookingEmailResult.NotSent)]
    [InlineData("visitor@example.com, other@example.com", BookingEmailResult.NotSent)]
    [InlineData("visitor@example.com\r\nBcc: other@example.com", BookingEmailResult.NotSent)]
    public async Task Bookings_change_without_an_email_when_the_address_is_missing_or_invalid(
        string? address, BookingEmailResult expected)
    {
        _repository.Booking = _repository.Booking with { CustomerEmail = address };

        Assert.Equal(expected, await ApproveAsync());
        Assert.Equal(expected, await CancelAsync());

        Assert.Equal(_now, _repository.Booking.ApprovedAt);
        Assert.Equal(_now, _repository.Booking.CancelledAt);
        Assert.Empty(_emails.Sent);
    }

    [Fact]
    public async Task Bookings_stay_changed_when_the_email_fails()
    {
        _emails.IsAccepting = false;

        Assert.Equal(BookingEmailResult.NotSent, await ApproveAsync());
        Assert.Equal(BookingEmailResult.NotSent, await CancelAsync());

        Assert.Equal(_now, _repository.Booking.ApprovedAt);
        Assert.Equal(_now, _repository.Booking.CancelledAt);
    }

    private Task<BookingEmailResult?> ApproveAsync() =>
        _service.ApproveAsync(PhotographerId, BookingId, CancellationToken.None);

    private Task<BookingEmailResult?> CancelAsync() =>
        _service.CancelAsync(PhotographerId, BookingId, CancellationToken.None);

    private sealed class FakePhotographerBookingRepository : IPhotographerBookingRepository
    {
        public PhotographerBooking Booking { get; set; } = new(
            BookingId,
            new DateOnly(2026, 6, 20),
            new TimeOnly(14, 0),
            new TimeOnly(16, 30),
            "Zoë Visitor",
            "visitor@example.com",
            null,
            null,
            null);

        public PhotographerContact Photographer { get; set; } =
            new("Test Photographer", "photographer@example.com", "555 0100");

        public bool IsLosingRace { get; set; }

        public Action OnUpdate { get; set; } = () => { };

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
            Task.FromResult(photographerId == PhotographerId && bookingId == BookingId ? Booking : null);

        public Task<PhotographerContact> GetPhotographerAsync(
            int photographerId, CancellationToken cancellationToken) =>
            Task.FromResult(Photographer);

        public Task<bool> CancelAsync(
            int photographerId, int bookingId, DateTime cancelledAt, CancellationToken cancellationToken) =>
            UpdateAsync(Booking with { CancelledAt = cancelledAt });

        public Task<bool> ApproveAsync(
            int photographerId, int bookingId, DateTime approvedAt, CancellationToken cancellationToken) =>
            UpdateAsync(Booking with { ApprovedAt = approvedAt });

        private Task<bool> UpdateAsync(PhotographerBooking updated)
        {
            if (IsLosingRace)
            {
                return Task.FromResult(false);
            }

            Booking = updated;
            OnUpdate();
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
