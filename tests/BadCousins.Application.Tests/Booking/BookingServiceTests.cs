using System.Globalization;
using BadCousins.Application.Booking;
using BadCousins.Application.Emails;
using BadCousins.Application.Gallery;
using BadCousins.Application.Tests.Emails;
using BadCousins.Domain.Entities;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Tests.Booking;

public sealed class BookingServiceTests
{
    private const int ExcludedPhotographerId = 7;

    // The second photographer’s event types, by how long they last.
    private const int TwoHours = 21;
    private const int OneHour = 22;
    private const int FourHours = 24;
    private const int TwelveHours = 25;

    private static readonly DateOnly _today = new(2026, 6, 15);

    private static readonly BookingRequest _valid = new(
        _today.AddDays(1), Hour(14), 2, "Test", "Visitor", "visitor@example.com", "555-0100", 21);

    private readonly FakeTimeProvider _time = new();
    private readonly FakeBookingRepository _repository = new();
    private readonly FakePhotographerContactRepository _contacts = new()
    {
        Photographer = new("Second Tester", "photographer@example.com", "555-0199")
    };
    private readonly FakeEmailSender _emails = new();
    private readonly BookingService _service;

    public BookingServiceTests()
    {
        var catalog = new BookingCatalog(
            _repository, Options.Create(new GalleryOptions { ExcludedPhotographerId = ExcludedPhotographerId }));

        _service = new BookingService(
            catalog,
            new BookingRequestChecker(catalog, new BookingCalendarService(_time), new BookingTimeService(_time)),
            _repository,
            _contacts,
            new NewBookingNotifier(_emails));
    }

    [Fact]
    public async Task GetPhotographers_leaves_out_the_excluded_photographer()
    {
        var photographers = await _service.GetPhotographersAsync(CancellationToken.None);

        Assert.Equal([2, 3, 4], photographers.Select(photographer => photographer.Id));
    }

    [Fact]
    public async Task GetEventTypes_lists_the_photographers_own_with_a_price_when_there_is_a_rate() =>
        Assert.Equal(
            [
                new(21, "Wedding", 30000m, 2), new(22, "Baptism", 1234.50m, 1), new(24, "Other", null, 4),
                new(25, "Festival", null, 12)
            ],
            await _service.GetEventTypesAsync(2, CancellationToken.None));

    [Theory]
    [InlineData(4)]
    [InlineData(99)]
    [InlineData(ExcludedPhotographerId)]
    public async Task GetEventTypes_is_empty_when_the_photographer_has_none_or_cannot_be_booked(int photographerId) =>
        Assert.Empty(await _service.GetEventTypesAsync(photographerId, CancellationToken.None));

    [Fact]
    public async Task Book_saves_the_booking_when_everything_is_valid()
    {
        Assert.Empty(await BookAsync(_valid));

        Assert.Equal(
            new NewBooking(
                _today.AddDays(1), Hour(14), Hour(16), 2, "Test", "Visitor", "visitor@example.com", "555-0100", "Wedding",
                30000m),
            Assert.Single(_repository.Saved));
    }

    [Fact]
    public async Task Book_trims_text_and_saves_no_phone_when_it_is_blank()
    {
        Assert.Empty(await BookAsync(
            _valid with { FirstName = " Test ", LastName = " Visitor ", Email = " visitor@example.com ", Phone = "  " }));

        var saved = Assert.Single(_repository.Saved);
        Assert.Equal(("Test", "Visitor", "visitor@example.com"), (saved.FirstName, saved.LastName, saved.Email));
        Assert.Null(saved.Phone);
    }

    [Fact]
    public async Task Book_saves_the_stored_name_when_the_event_type_has_no_price()
    {
        Assert.Empty(await BookAsync(_valid with { EventTypeId = 24 }));

        var saved = Assert.Single(_repository.Saved);
        Assert.Equal("Other", saved.EventType);
        Assert.Null(saved.Price);
        Assert.All(_emails.Sent, email => Assert.Contains("\r\nEvent type: Other\r\n", email.Body));
    }

    [Fact]
    public async Task Book_refuses_the_booking_when_no_event_type_is_chosen()
    {
        var errors = await BookAsync(_valid with { EventTypeId = null });

        Assert.Equal(new BookingError("EventTypeId", "Choose an event type."), Assert.Single(errors));
        Assert.Empty(_repository.Saved);
    }

    [Theory]
    [InlineData(23)]
    [InlineData(71)]
    [InlineData(99)]
    [InlineData(-1)]
    public async Task Book_refuses_the_event_type_when_it_is_another_photographers_or_unknown(int eventTypeId)
    {
        var errors = await BookAsync(_valid with { EventTypeId = eventTypeId });

        Assert.Equal(
            new BookingError(
                "EventTypeId", "That event type isn’t available with this photographer. Please choose another one."),
            Assert.Single(errors));
        Assert.Empty(_repository.Saved);
    }

    [Fact]
    public async Task Book_saves_no_event_type_when_the_photographer_has_none()
    {
        Assert.Empty(await BookAsync(_valid with { PhotographerId = 4, EventTypeId = null }));

        var saved = Assert.Single(_repository.Saved);
        Assert.Null(saved.EventType);
        Assert.Equal((Hour(14), Hour(16)), (saved.From, saved.To));
    }

    [Fact]
    public async Task Book_refuses_an_event_type_when_the_photographer_has_none()
    {
        var errors = await BookAsync(_valid with { PhotographerId = 4 });

        Assert.Equal(
            new BookingError(
                "EventTypeId", "This photographer has no event types to choose from. Please save your booking again."),
            Assert.Single(errors));
        Assert.Empty(_repository.Saved);
    }

    [Fact]
    public async Task Book_returns_an_error_for_each_required_field_when_nothing_is_entered()
    {
        var errors = await BookAsync(new BookingRequest(null, null, null, null, " ", null, null, null));

        Assert.Equal(
            ["Date", "PhotographerId", "From", "FirstName", "LastName", "Email"],
            errors.Select(error => error.Field));
        Assert.Empty(_repository.Saved);
    }

    [Theory]
    [InlineData("2026-06-15")]
    [InlineData("2028-12-31")]
    public async Task Book_accepts_the_first_and_last_dates_offered(string date) =>
        Assert.Empty(await BookAsync(_valid with { Date = DateOnly.Parse(date, CultureInfo.InvariantCulture) }));

    [Theory]
    [InlineData("2026-06-14")]
    [InlineData("2029-01-01")]
    [InlineData("0001-01-01")]
    [InlineData("9999-12-31")]
    public Task Book_refuses_the_date_when_it_is_past_or_out_of_range(string date) =>
        AssertRefusedAsync(_valid with { Date = DateOnly.Parse(date, CultureInfo.InvariantCulture) }, "Date");

    [Theory]
    [InlineData(9, OneHour, 10)]
    [InlineData(20, OneHour, 21)]
    [InlineData(19, TwoHours, 21)]
    [InlineData(9, TwelveHours, 21)]
    public async Task Book_saves_the_end_from_the_event_types_hours(int from, int eventTypeId, int expectedTo)
    {
        Assert.Empty(await BookAsync(_valid with { From = Hour(from), EventTypeId = eventTypeId }));

        var saved = Assert.Single(_repository.Saved);
        Assert.Equal((Hour(from), Hour(expectedTo)), (saved.From, saved.To));
    }

    [Theory]
    [InlineData("08:00")]
    [InlineData("14:30")]
    [InlineData("21:00")]
    public Task Book_refuses_the_start_time_when_it_is_not_offered(string from) =>
        AssertRefusedAsync(_valid with { From = TimeOnly.Parse(from) }, "From");

    [Theory]
    [InlineData(20, TwoHours)]
    [InlineData(10, TwelveHours)]
    public Task Book_refuses_the_start_time_when_the_event_would_end_after_closing(int from, int eventTypeId) =>
        AssertRefusedAsync(_valid with { From = Hour(from), EventTypeId = eventTypeId }, "From");

    [Fact]
    public Task Book_refuses_a_late_start_when_the_photographer_has_no_event_types() =>
        AssertRefusedAsync(_valid with { PhotographerId = 4, EventTypeId = null, From = Hour(20) }, "From");

    [Fact]
    public Task Book_refuses_the_start_time_when_it_has_passed_today()
    {
        _time.UtcNow = _time.UtcNow.AddHours(2).AddSeconds(1);

        return AssertRefusedAsync(_valid with { Date = _today }, "From");
    }

    [Fact]
    public async Task Book_accepts_the_start_time_when_it_is_exactly_now()
    {
        _time.UtcNow = _time.UtcNow.AddHours(2);

        Assert.Empty(await BookAsync(_valid with { Date = _today }));
    }

    [Theory]
    [InlineData(ExcludedPhotographerId)]
    [InlineData(99)]
    [InlineData(-1)]
    public Task Book_refuses_the_photographer_when_excluded_or_unknown(int photographerId) =>
        AssertRefusedAsync(_valid with { PhotographerId = photographerId }, "PhotographerId");

    [Fact]
    public async Task Book_accepts_text_when_it_exactly_fits_the_columns() =>
        Assert.Empty(await BookAsync(_valid with
        {
            FirstName = new string('a', 50),
            LastName = new string('b', 50),
            Email = new string('c', 243) + "@example.com",
            Phone = new string('1', 20)
        }));

    [Fact]
    public async Task Book_refuses_text_when_it_is_too_long_for_the_columns()
    {
        var errors = await BookAsync(_valid with
        {
            FirstName = new string('a', 51),
            LastName = new string('b', 51),
            Email = new string('c', 244) + "@example.com",
            Phone = new string('1', 21)
        });

        Assert.Equal(["FirstName", "LastName", "Email", "Phone"], errors.Select(error => error.Field));
        Assert.Empty(_repository.Saved);
    }

    [Theory]
    [InlineData("visitor")]
    [InlineData("@example.com")]
    [InlineData("visitor@")]
    [InlineData("one@example.com@example.com")]
    public Task Book_refuses_the_email_when_it_is_not_an_address(string email) =>
        AssertRefusedAsync(_valid with { Email = email }, "Email");

    [Theory]
    [InlineData(14, TwoHours)]
    [InlineData(13, TwoHours)]
    [InlineData(15, TwoHours)]
    [InlineData(13, FourHours)]
    [InlineData(14, OneHour)]
    public Task Book_refuses_the_time_when_it_overlaps_another_booking(int from, int eventTypeId) =>
        AssertRefusedAfterValidAsync(from, eventTypeId);

    [Theory]
    [InlineData(16, OneHour)]
    [InlineData(16, TwoHours)]
    [InlineData(12, TwoHours)]
    [InlineData(13, OneHour)]
    public Task Book_refuses_the_time_when_it_leaves_no_rest_between_bookings(int from, int eventTypeId) =>
        AssertRefusedAfterValidAsync(from, eventTypeId);

    [Theory]
    [InlineData(14, TwoHours)]
    [InlineData(16, OneHour)]
    public async Task Book_suggests_only_another_time_or_date_when_the_time_is_taken(int from, int eventTypeId)
    {
        await BookAsync(_valid);

        var errors = await BookAsync(_valid with { From = Hour(from), EventTypeId = eventTypeId });

        Assert.Equal(
            "That time isn’t available with this photographer. Please choose another time or date.",
            Assert.Single(errors).Message);
    }

    [Theory]
    [InlineData(12, OneHour)]
    [InlineData(11, TwoHours)]
    [InlineData(17, TwoHours)]
    public async Task Book_accepts_the_time_when_it_leaves_an_hour_of_rest(int from, int eventTypeId)
    {
        await BookAsync(_valid);

        Assert.Empty(await BookAsync(_valid with { From = Hour(from), EventTypeId = eventTypeId }));
    }

    [Fact]
    public async Task Book_accepts_the_same_time_for_another_photographer_or_date()
    {
        await BookAsync(_valid);

        Assert.Empty(await BookAsync(_valid with { PhotographerId = 3, EventTypeId = 23 }));
        Assert.Empty(await BookAsync(_valid with { Date = _today.AddDays(2) }));
    }

    [Fact]
    public async Task Book_accepts_the_time_when_the_booking_there_is_cancelled()
    {
        await BookAsync(_valid);
        _repository.CancelledAt = _time.UtcNow.DateTime;

        Assert.Empty(await BookAsync(_valid));
    }

    [Fact]
    public async Task Book_emails_the_photographer_the_customers_details_when_it_is_saved()
    {
        await BookAsync(_valid);

        var email = GetEmailTo("photographer@example.com");
        Assert.Equal("visitor@example.com", email.ReplyTo);
        Assert.Equal("New booking on Tuesday 16 June 2026", email.Subject);
        Assert.Equal(
            """
            Hello Second Tester,

            You have a new booking. Its time is now taken on the site.

            Date: Tuesday 16 June 2026
            Time: 2:00 PM to 4:00 PM (2 hours)
            Event type: Wedding (₱30,000)

            Customer: Test Visitor
            Email: visitor@example.com
            Phone: 555-0100

            To approve or cancel it, sign in on the website and open Your bookings. To ask the customer something, reply to this email.

            Bad Cousins Photography
            """.ReplaceLineEndings("\r\n"),
            email.Body);
    }

    [Fact]
    public async Task Book_emails_the_customer_that_it_is_not_confirmed_yet_when_it_is_saved()
    {
        var result = await _service.BookAsync(_valid, CancellationToken.None);

        Assert.True(result.IsCustomerEmailed);
        Assert.Equal(Assert.Single(_repository.Saved), result.Booking);
        Assert.Equal(2, _emails.Sent.Count);
        Assert.All(_emails.Sent, email => Assert.Null(email.Html));
        var email = GetEmailTo("visitor@example.com");
        Assert.Equal("photographer@example.com", email.ReplyTo);
        Assert.Equal("We received your booking for Tuesday 16 June 2026", email.Subject);
        Assert.Equal(
            """
            Hello,

            Thank you for your booking. It isn’t confirmed yet: your photographer will check it, and we’ll email you when it is approved or cancelled.

            Date: Tuesday 16 June 2026
            Time: 2:00 PM to 4:00 PM (2 hours)
            Photographer: Second Tester
            Event type: Wedding (₱30,000)

            If you have any questions, or didn’t make this booking, reply to this email or contact your photographer:

            Second Tester
            Email: photographer@example.com
            Phone: 555-0199

            Thank you,
            Bad Cousins Photography
            """.ReplaceLineEndings("\r\n"),
            email.Body);
    }

    [Fact]
    public async Task Book_repeats_nothing_typed_to_the_customer_because_the_address_may_be_someone_elses()
    {
        await BookAsync(_valid with { FirstName = "Typed-first", LastName = "Typed-last", Phone = "Typed-phone" });

        var email = GetEmailTo("visitor@example.com");
        Assert.DoesNotContain("Typed", email.Subject + email.Body);
    }

    [Fact]
    public async Task Book_keeps_typed_text_on_one_line_when_it_contains_line_breaks()
    {
        await BookAsync(_valid with { FirstName = "Test\r\nBcc: other@example.com", Phone = "1\u2028Time: now" });

        var email = GetEmailTo("photographer@example.com");
        Assert.Contains("\r\nCustomer: Test  Bcc: other@example.com Visitor\r\n", email.Body);
        Assert.Contains("\r\nPhone: 1 Time: now\r\n", email.Body);
        Assert.Equal("New booking on Tuesday 16 June 2026", email.Subject);
    }

    [Fact]
    public async Task Book_leaves_out_of_the_emails_what_there_is_none_of()
    {
        await BookAsync(_valid with { PhotographerId = 4, EventTypeId = null, Phone = null });

        Assert.Equal(2, _emails.Sent.Count);
        Assert.All(_emails.Sent, email => Assert.DoesNotContain("Event type:", email.Body));
        Assert.DoesNotContain("Phone:", GetEmailTo("photographer@example.com").Body);
    }

    [Fact]
    public async Task Book_sends_nothing_when_the_booking_is_refused()
    {
        await BookAsync(_valid);
        _emails.Sent.Clear();

        var taken = await _service.BookAsync(_valid, CancellationToken.None);
        var incomplete = await _service.BookAsync(_valid with { Email = null }, CancellationToken.None);

        Assert.Null(taken.Booking);
        Assert.Null(incomplete.Booking);
        Assert.False(taken.IsCustomerEmailed);
        Assert.False(incomplete.IsCustomerEmailed);
        Assert.Empty(_emails.Sent);
    }

    [Fact]
    public async Task Book_sends_the_emails_only_after_the_booking_is_saved()
    {
        var savedAtEachEmail = new List<int>();
        _emails.OnSend = _ => savedAtEachEmail.Add(_repository.Saved.Count);

        await BookAsync(_valid);

        Assert.Equal([1, 1], savedAtEachEmail);
    }

    [Fact]
    public async Task Book_keeps_the_booking_when_the_emails_fail()
    {
        _emails.IsAccepting = false;

        var result = await _service.BookAsync(_valid, CancellationToken.None);

        Assert.Empty(result.Errors);
        Assert.False(result.IsCustomerEmailed);
        Assert.Single(_repository.Saved);
    }

    [Fact]
    public async Task Book_still_emails_the_customer_when_the_photographers_address_is_invalid()
    {
        _contacts.Photographer = _contacts.Photographer with { Email = "photographer" };

        Assert.True((await _service.BookAsync(_valid, CancellationToken.None)).IsCustomerEmailed);

        Assert.Equal("visitor@example.com", Assert.Single(_emails.Sent).To);
    }

    [Fact]
    public async Task Book_still_saves_and_emails_when_the_browser_disconnects_during_the_save()
    {
        using var browser = new CancellationTokenSource();
        _repository.OnAdd = token =>
        {
            browser.Cancel();
            token.ThrowIfCancellationRequested();
        };
        _emails.OnSend = token => token.ThrowIfCancellationRequested();

        Assert.True((await _service.BookAsync(_valid, browser.Token)).IsCustomerEmailed);

        Assert.Single(_repository.Saved);
        Assert.Equal(2, _emails.Sent.Count);
    }

    private EmailMessage GetEmailTo(string address) => Assert.Single(_emails.Sent, email => email.To == address);

    private async Task<IReadOnlyList<BookingError>> BookAsync(BookingRequest request) =>
        (await _service.BookAsync(request, CancellationToken.None)).Errors;

    private async Task AssertRefusedAsync(BookingRequest request, string expectedField)
    {
        var errors = await BookAsync(request);

        Assert.Equal(expectedField, Assert.Single(errors).Field);
        Assert.Empty(_repository.Saved);
    }

    /// <summary>Expects the time to be refused once the valid booking, 2 PM to 4 PM, is saved.</summary>
    private async Task AssertRefusedAfterValidAsync(int from, int eventTypeId)
    {
        await BookAsync(_valid);

        var errors = await BookAsync(_valid with { From = Hour(from), EventTypeId = eventTypeId });

        Assert.Equal("From", Assert.Single(errors).Field);
        Assert.Single(_repository.Saved);
    }

    private static TimeOnly Hour(int hour) => new(hour, 0);

    private sealed class FakeBookingRepository : IBookingRepository
    {
        private readonly BookingPhotographer[] _photographers =
            [
                new(2, "Second Tester"), new(3, "Third Tester"), new(4, "Fourth Tester"),
                new(ExcludedPhotographerId, "Excluded Tester")
            ];

        private readonly (int PhotographerId, BookingEventType EventType)[] _eventTypes =
            [
                (2, new(TwoHours, "Wedding", 30000m, 2)), (2, new(OneHour, "Baptism", 1234.50m, 1)),
                (3, new(23, "Wedding", 28000m, 2)),
                (2, new(FourHours, "Other", null, 4)), (2, new(TwelveHours, "Festival", null, 12)),
                (ExcludedPhotographerId, new(71, "Wedding", 50000m, 2))
            ];

        public List<NewBooking> Saved { get; } = [];

        public DateTime? CancelledAt { get; set; }

        public Action<CancellationToken> OnAdd { get; set; } = _ => { };

        public Task<IReadOnlyList<BookingPhotographer>> ListPhotographersExceptAsync(
            int photographerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<BookingPhotographer>>(
                _photographers.Where(photographer => photographer.Id != photographerId).ToList());

        public Task<IReadOnlyList<BookingEventType>> ListEventTypesAsync(
            int photographerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<BookingEventType>>(
                _eventTypes.Where(added => added.PhotographerId == photographerId).Select(added => added.EventType).ToList());

        public Task<IReadOnlyList<TakenTime>> ListTakenTimesAsync(
            int photographerId, DateOnly firstDate, DateOnly lastDate, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> TryAddAsync(NewBooking booking, CancellationToken cancellationToken)
        {
            OnAdd(cancellationToken);

            if (Saved.Select(CreateSchedule).AsQueryable().OverlappingWith(booking).Any())
            {
                return Task.FromResult(false);
            }

            Saved.Add(booking);
            return Task.FromResult(true);
        }

        private Schedule CreateSchedule(NewBooking booking) => new()
        {
            PhotographerId = booking.PhotographerId,
            Date = booking.Date,
            StartTime = booking.From,
            EndTime = booking.To,
            CancelledAt = CancelledAt
        };
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
