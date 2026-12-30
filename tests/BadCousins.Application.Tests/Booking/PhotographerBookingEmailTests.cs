using BadCousins.Application.Booking;
using BadCousins.Application.Emails;
using BadCousins.Application.Tests.Emails;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Tests.Booking;

public sealed class PhotographerBookingEmailTests
{
    private const int PhotographerId = 2;
    private const int BookingId = 10;

    private static readonly DateTime _now = new(2026, 6, 15, 14, 0, 0);

    private readonly FakePhotographerBookingRepository _repository = new();
    private readonly FakePhotographerContactRepository _contacts = new();
    private readonly FakePaymentCodeRepository _codes = new();
    private readonly FakeEmailSender _emails = new();
    private readonly PhotographerBookingService _service;

    public PhotographerBookingEmailTests() =>
        _service = new(
            _repository,
            _contacts,
            _codes,
            _emails,
            Options.Create(new BookingOptions { ReservationFee = 1500.50m }),
            new FakeTimeProvider());

    [Fact]
    public async Task Approve_sends_one_approval_email_when_the_booking_changes()
    {
        byte[] image = [0xFF, 0xD8, 0xFF, 1, 2, 3];
        _codes.Saved.Add((PhotographerId, new("Example Pay", "Zoë Account", image)));
        _codes.Saved.Add((3, new("Other Pay", "Someone Else", image)));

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
            Time: 2:00 PM to 4:30 PM (2 hours 30 minutes)
            Photographer: Test Photographer

            Reservation fee: ₱1,500.50

            Pay with: Example Pay
            Account name: Zoë Account

            If you can’t see a QR code under each account name, turn on pictures in your email app or reply to this email.

            If you have any questions, reply to this email or contact your photographer:

            Test Photographer
            Email: photographer@example.com
            Phone: 555 0100

            Thank you,
            Bad Cousins Photography
            """.ReplaceLineEndings("\r\n"),
            email.Body);
        Assert.NotNull(email.Html);
        Assert.Contains(
            """
            <p style="margin:0 0 16px">Hello Zo&#235; Visitor,</p>
            <p style="margin:0 0 16px">Good news! Your booking is approved.</p>
            <p style="margin:0 0 16px">Date: Saturday 20 June 2026<br>
            Time: 2:00 PM to 4:30 PM (2 hours 30 minutes)<br>
            Photographer: Test Photographer</p>
            <p style="margin:0 0 16px">Reservation fee: ₱1,500.50</p>
            <p style="margin:0 0 16px">Pay with: Example Pay<br>
            Account name: Zo&#235; Account</p>
            <p style="margin:0 0 16px"><img src="cid:qr-code-1@badcousins" alt="QR code. Pay with: Example Pay. Account name: Zo&#235; Account" width="360" style="display:block;width:100%;max-width:360px;height:auto;background-color:#ffffff"></p>
            <p style="margin:0 0 16px">If you can’t see a QR code under each account name, turn on pictures in your email app or reply to this email.</p>
            <p style="margin:0 0 16px">If you have any questions, reply to this email or contact your photographer:</p>
            <p style="margin:0 0 16px">Test Photographer<br>
            Email: photographer@example.com<br>
            Phone: 555 0100</p>
            <p style="margin:0 0 16px">Thank you,<br>
            Bad Cousins Photography</p>
            """.ReplaceLineEndings("\r\n"),
            email.Html.Body);
        Assert.Equal(new EmailImage("qr-code-1@badcousins", "image/jpeg", image), Assert.Single(email.Html.Images));
    }

    [Fact]
    public async Task Approve_shows_every_code_that_is_an_image()
    {
        byte[] jpeg = [0xFF, 0xD8, 0xFF];
        byte[] gif = [.. "GIF89a"u8];
        _codes.Saved.Add((PhotographerId, new("First Pay", "First Account", jpeg)));
        _codes.Saved.Add((PhotographerId, new("Broken Pay", "Broken Account", [1, 2, 3])));
        _codes.Saved.Add((PhotographerId, new("Second Pay", "Second Account", gif)));

        Assert.Equal(BookingEmailResult.Sent, await ApproveAsync());

        var email = Assert.Single(_emails.Sent);
        Assert.Contains(
            "\r\n\r\nPay with: First Pay\r\nAccount name: First Account"
                + "\r\n\r\nPay with: Second Pay\r\nAccount name: Second Account\r\n\r\n",
            email.Body);
        Assert.DoesNotContain("Broken", email.Body);
        Assert.NotNull(email.Html);
        Assert.Equal(
            [
                new EmailImage("qr-code-1@badcousins", "image/jpeg", jpeg),
                new EmailImage("qr-code-2@badcousins", "image/gif", gif)
            ],
            email.Html.Images);
        Assert.Contains(
            """<img src="cid:qr-code-1@badcousins" alt="QR code. Pay with: First Pay. Account name: First Account" """,
            email.Html.Body);
        Assert.Contains(
            """<img src="cid:qr-code-2@badcousins" alt="QR code. Pay with: Second Pay. Account name: Second Account" """,
            email.Html.Body);
        Assert.DoesNotContain("Broken", email.Html.Body);
    }

    [Fact]
    public async Task Approve_encodes_every_stored_value_in_the_html()
    {
        const string Hostile = "\"><script>'&\r\n";
        const string Encoded = "&quot;&gt;&lt;script&gt;&#39;&amp;";
        _repository.Booking = _repository.Booking with { CustomerName = $"Customer{Hostile}" };
        _contacts.Photographer = new($"Photographer{Hostile}", $"Email{Hostile}", $"Phone{Hostile}");
        _codes.Saved.Add((PhotographerId, new($"Type{Hostile}", $"Account{Hostile}", [0xFF, 0xD8, 0xFF])));

        await ApproveAsync();

        var html = Assert.Single(_emails.Sent).Html;
        Assert.NotNull(html);
        Assert.DoesNotContain("<script", html.Body);
        Assert.Contains($"Hello Customer{Encoded}  ,</p>", html.Body);
        Assert.Contains($"Photographer: Photographer{Encoded}  </p>", html.Body);
        Assert.Contains($"Email: Email{Encoded}", html.Body);
        Assert.Contains($"Phone: Phone{Encoded}", html.Body);
        Assert.Contains($"Pay with: Type{Encoded}  <br>\r\nAccount name: Account{Encoded}  </p>", html.Body);
        Assert.Contains($"alt=\"QR code. Pay with: Type{Encoded}  . Account name: Account{Encoded}  \"", html.Body);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Approve_says_to_ask_how_to_pay_when_there_is_no_usable_code(bool hasBrokenCode)
    {
        if (hasBrokenCode)
        {
            _codes.Saved.Add((PhotographerId, new("Broken Pay", "Broken Account", [])));
        }

        Assert.Equal(BookingEmailResult.Sent, await ApproveAsync());

        var email = Assert.Single(_emails.Sent);
        Assert.Null(email.Html);
        Assert.Contains(
            "\r\nReservation fee: ₱1,500.50\r\nTo find out how to pay it, reply to this email.\r\n\r\n", email.Body);
        Assert.DoesNotContain("QR code", email.Body);
    }

    [Fact]
    public async Task Cancel_sends_one_cancellation_email_when_the_booking_changes()
    {
        _codes.Saved.Add((PhotographerId, new("Example Pay", "Test Account", [0xFF, 0xD8, 0xFF])));

        Assert.Equal(BookingEmailResult.Sent, await CancelAsync());

        var email = Assert.Single(_emails.Sent);
        Assert.Equal("visitor@example.com", email.To);
        Assert.Equal("photographer@example.com", email.ReplyTo);
        Assert.Equal("Your booking on Saturday 20 June 2026 is cancelled", email.Subject);
        Assert.Null(email.Html);
        Assert.Equal(
            """
            Hello Zoë Visitor,

            We’re sorry, but your booking is cancelled.

            Date: Saturday 20 June 2026
            Time: 2:00 PM to 4:30 PM (2 hours 30 minutes)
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
        _contacts.Photographer = _contacts.Photographer with { Phone = phone };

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
            null,
            null,
            null);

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
