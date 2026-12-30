using System.Text.RegularExpressions;
using BadCousins.Web.Limits;
using BadCousins.Web.Links;
using BadCousins.Web.Tests.Fakes;
using BadCousins.Web.Tests.Links;

namespace BadCousins.Web.Tests.Pages;

public sealed class BookTests : IDisposable
{
    private const string LockedHeading = "Book a shoot with Second Tester</h1>";
    private const string OpenHeading = "Book a shoot</h1>";
    private const string Selector = "<select id=\"photographer\"";
    private const string Notice = "That photographer isn’t available.";
    private const string EventTypes = "event-type";
    private const string EventTypeSelector = "<select id=\"event-type\"";
    private const string SelectedBaptism = "selected=\"selected\">Baptism (₱1,234.50), 3 hours</option>";

    private static readonly string[] _secondsOptions =
        ["Choose an event type", "Wedding (₱30,000), 2 hours", "Baptism (₱1,234.50), 3 hours", "Other, 12 hours"];

    private readonly TestSite _site = new();
    private readonly Visitor _visitor;

    public BookTests() => _visitor = _site.CreateVisitor();

    public void Dispose() => _site.Dispose();

    [Fact]
    public async Task Photographer_is_locked_when_the_link_has_their_token() =>
        AssertLocked(await GetLinkedPageAsync());

    [Fact]
    public async Task Photographer_stays_locked_when_other_months_are_shown()
    {
        var page = await GetLinkedPageAsync();
        var showMonths = Html.GetAddress(page, link => link.EndsWith("handler=Months", StringComparison.Ordinal));

        var response = await _visitor.SubmitAsync(page, showMonths, ("month", "9"), ("year", "2026"));

        var months = await Visitor.ReadPageAsync(response);
        Assert.Contains("<caption>September 2026</caption>", months);
        AssertLocked(months);
    }

    [Fact]
    public async Task Photographer_stays_locked_when_the_booking_is_refused()
    {
        var page = await GetLinkedPageAsync();

        var refused = await Visitor.ReadPageAsync(await _visitor.SubmitAsync(page, Html.GetFormAddress(page)));

        Assert.Contains("Your booking isn’t saved yet", refused);
        AssertLocked(refused);
        Assert.Empty(_site.NewBookings.Saved);
    }

    [Fact]
    public async Task Booking_is_for_the_locked_photographer_when_the_form_names_another()
    {
        var page = await GetLinkedPageAsync();

        var response = await _visitor.SubmitAsync(
            page,
            Html.GetFormAddress(page),
            ("PhotographerId", $"{FakePhotographer.Third.Id}"),
            ("date", "2026-06-16"),
            ("from", "10:00"),
            ("FirstName", "Test"),
            ("LastName", "Visitor"),
            ("Email", "visitor@example.com"),
            ("EventTypeId", $"{FakeEventType.Wedding.Id}"));

        Visitor.AssertRedirect("/BookingConfirmed", response);
        Assert.Equal(FakePhotographer.Second.Id, Assert.Single(_site.NewBookings.Saved).PhotographerId);
        Assert.Contains(
            "Tuesday 16 June 2026, 10:00 AM to 12:00 PM, with Second Tester.",
            await _visitor.GetPageAsync("/BookingConfirmed"));
    }

    [Theory]
    [InlineData(BadToken.PlainNumber)]
    [InlineData(BadToken.Altered)]
    [InlineData(BadToken.WrongKind)]
    public async Task Photographer_is_not_locked_when_the_token_is_bad(BadToken problem) =>
        AssertOpenWithNotice(await GetPageAsync(
            _site.Links.CreateBad(problem, LinkKind.Photographer, FakePhotographer.Second.Id)));

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public async Task Photographer_is_not_locked_when_excluded_or_unknown(int photographerId) =>
        AssertOpenWithNotice(await GetPageAsync(_site.Links.Create(LinkKind.Photographer, photographerId)));

    [Fact]
    public async Task Page_shows_no_notice_when_the_address_names_no_photographer()
    {
        var page = await _visitor.GetPageAsync("/Book");

        Assert.Contains(OpenHeading, page);
        Assert.Contains(Selector, page);
        Assert.DoesNotContain(Notice, page);
    }

    [Fact]
    public async Task Times_taken_by_a_booking_and_its_rest_are_crossed_out_alike()
    {
        _site.NewBookings.TakenTimes.Add(
            (FakePhotographer.Second.Id, new(new(2026, 6, 16), new(14, 0), new(16, 0))));

        var page = await ShowTimesAsync(FakePhotographer.Second, FakeEventType.Wedding, ("date", "2026-06-16"));

        foreach (var time in new[] { "12:00 PM", "1:00 PM", "2:00 PM", "3:00 PM", "4:00 PM" })
        {
            Assert.Contains($"<s>{time}</s><span class=\"visually-hidden\"> is not available</span>", page);
        }

        Assert.Contains("<s>8:00 PM</s><span class=\"visually-hidden\"> would end too late</span>", page);
        Assert.Equal(["09:00", "10:00", "11:00", "17:00", "18:00", "19:00"], GetOfferedTimes(page));
    }

    [Fact]
    public async Task Start_time_is_cleared_with_a_notice_when_the_event_type_no_longer_fits_it()
    {
        const string notice = "The start time you chose isn’t available.";
        (string, string)[] choices = [("date", "2026-06-16"), ("from", "10:00")];

        var fitting = await ShowTimesAsync(FakePhotographer.Second, FakeEventType.Wedding, choices);
        var tooLong = await ShowTimesAsync(FakePhotographer.Second, FakeEventType.WithoutPrice, choices);

        Assert.Matches("id=\"from-10:00\"[^>]* checked=\"checked\"", fitting);
        Assert.DoesNotContain(notice, fitting);
        Assert.Equal(["09:00"], GetOfferedTimes(tooLong));
        Assert.DoesNotMatch("id=\"from-[^>]* checked=\"checked\"", tooLong);
        Assert.Contains(notice, tooLong);
    }

    [Fact]
    public async Task Date_is_crossed_out_when_no_start_fits_the_event_type()
    {
        const string crossedOut = "<s>16</s><span class=\"visually-hidden\"> has no free times</span>";
        _site.NewBookings.TakenTimes.Add(
            (FakePhotographer.Second.Id, new(new(2026, 6, 16), new(14, 0), new(16, 0))));

        var fitting = await ShowTimesAsync(FakePhotographer.Second, FakeEventType.Wedding, ("date", "2026-06-16"));
        var tooLong = await ShowTimesAsync(FakePhotographer.Second, FakeEventType.WithoutPrice, ("date", "2026-06-16"));

        Assert.DoesNotContain(crossedOut, fitting);
        Assert.Contains(crossedOut, tooLong);
        Assert.Contains("The date you chose has no free times.", tooLong);
    }

    [Fact]
    public async Task Page_asks_for_an_event_type_until_one_is_chosen()
    {
        const string request = "Choose an event type to see which dates and times are long enough for it.";

        Assert.Contains(request, await GetLinkedPageAsync());
        Assert.DoesNotContain(request, await ShowTimesAsync(FakePhotographer.Second, FakeEventType.Wedding));
        Assert.DoesNotContain(
            request, await ShowTimesAsync(FakePhotographer.WithTemporaryPassword, FakeEventType.Wedding));
    }

    [Fact]
    public async Task End_time_is_ignored_when_the_address_or_the_form_has_one()
    {
        var page = await _visitor.GetPageAsync("/Book?from=10:00&to=11:00");

        Assert.Matches("id=\"from-10:00\"[^>]* checked=\"checked\"", page);
        Assert.DoesNotContain("name=\"to\"", page);
        Assert.DoesNotContain("To time", page);

        var response = await BookAsync(
            FakePhotographer.Second, ("EventTypeId", $"{FakeEventType.Baptism.Id}"), ("to", "11:00"));

        Visitor.AssertRedirect("/BookingConfirmed", response);
        Assert.Equal(new TimeOnly(13, 0), Assert.Single(_site.NewBookings.Saved).To);
        Assert.Contains("10:00 AM to 1:00 PM, with", await _visitor.GetPageAsync("/BookingConfirmed"));
        Assert.All(
            _site.Emails.Sent, email => Assert.Contains("\r\nTime: 10:00 AM to 1:00 PM (3 hours)\r\n", email.Body));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a time")]
    public async Task Booking_is_refused_when_the_start_time_is_missing_or_unreadable(string from)
    {
        var refused = await Visitor.ReadPageAsync(await _visitor.SubmitAsync(
            await _visitor.GetPageAsync("/Book"),
            "/Book",
            ("PhotographerId", $"{FakePhotographer.Second.Id}"),
            ("EventTypeId", $"{FakeEventType.Wedding.Id}"),
            ("date", "2026-06-16"),
            ("from", from),
            ("FirstName", "Test"),
            ("LastName", "Visitor"),
            ("Email", "visitor@example.com")));

        Assert.Contains("Choose a start time.</span>", refused);
        Assert.Empty(_site.NewBookings.Saved);
    }

    [Fact]
    public async Task Event_types_are_the_locked_photographers_in_order_with_their_prices() =>
        Assert.Equal(_secondsOptions, Html.GetOptions(await GetLinkedPageAsync(), EventTypes));

    [Fact]
    public async Task Event_types_are_between_the_photographer_and_the_times_outside_the_popup()
    {
        var page = await ShowTimesAsync(FakePhotographer.Second, FakeEventType.Wedding);

        string[] parts = [Selector, EventTypeSelector, "<section id=\"times\"", "<dialog id=\"details\""];
        var positions = parts.Select(part => page.IndexOf(part, StringComparison.Ordinal)).ToList();

        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.Order(), positions);
    }

    [Fact]
    public async Task Event_types_wait_for_a_photographer_when_none_is_chosen()
    {
        var page = await _visitor.GetPageAsync("/Book");

        Assert.DoesNotContain(EventTypeSelector, page);
        Assert.Contains("Choose a photographer to see their event types.", page);
    }

    [Fact]
    public async Task Event_types_follow_the_photographer_when_times_are_shown()
    {
        var second = await ShowTimesAsync(FakePhotographer.Second, FakeEventType.Baptism);
        var third = await ShowTimesAsync(FakePhotographer.Third, FakeEventType.Baptism);

        Assert.Equal(_secondsOptions, Html.GetOptions(second, EventTypes));
        Assert.Contains(SelectedBaptism, second);
        Assert.Equal(["Choose an event type", "Wedding (₱28,000), 1 hour"], Html.GetOptions(third, EventTypes));
        Assert.DoesNotContain("selected=\"selected\">", Html.GetSelector(third, EventTypes));
    }

    [Fact]
    public async Task Event_type_is_left_out_when_the_photographer_has_none()
    {
        var page = await ShowTimesAsync(FakePhotographer.WithTemporaryPassword, FakeEventType.Wedding);

        Assert.DoesNotContain(EventTypeSelector, page);
        Assert.DoesNotContain("Choose a photographer to see their event types.", page);
    }

    [Fact]
    public async Task Booking_is_saved_without_an_event_type_when_the_photographer_has_none()
    {
        var response = await BookAsync(FakePhotographer.WithTemporaryPassword);

        Visitor.AssertRedirect("/BookingConfirmed", response);
        Assert.Null(Assert.Single(_site.NewBookings.Saved).EventType);
        Assert.DoesNotContain("Event type:", await _visitor.GetPageAsync("/BookingConfirmed"));
    }

    [Theory]
    [InlineData(true, "We’ve emailed you the details.")]
    [InlineData(false, "We couldn’t email you the details")]
    public async Task Confirmation_says_whether_the_customer_was_emailed(bool isAccepting, string message)
    {
        _site.Emails.IsAccepting = isAccepting;

        var response = await BookAsync(FakePhotographer.Second, ("EventTypeId", $"{FakeEventType.Wedding.Id}"));

        Visitor.AssertRedirect("/BookingConfirmed", response);
        Assert.Equal(
            ["second@example.com", "visitor@example.com"], _site.Emails.Sent.Select(email => email.To).Order());
        Assert.Contains(message, await _visitor.GetPageAsync("/BookingConfirmed"));
        Assert.Contains(message, await _visitor.GetPageAsync("/BookingConfirmed"));
    }

    [Fact]
    public async Task Booking_is_refused_when_the_network_has_reached_the_limit()
    {
        for (var i = 0; i < BookingLimit.Bookings; i++)
        {
            // Refused ones between do not count.
            await Visitor.ReadPageAsync(await BookAsync(FakePhotographer.Second));
            Visitor.AssertRedirect("/BookingConfirmed", await BookAsync(FakePhotographer.WithTemporaryPassword));
        }

        var refused = await Visitor.ReadPageAsync(await BookAsync(FakePhotographer.WithTemporaryPassword));

        Assert.Contains("Too many bookings have been made from your network", refused);
        Assert.Contains("value=\"visitor@example.com\"", refused);
        AssertPopupIsClosed(refused);
        Assert.Equal(BookingLimit.Bookings, _site.NewBookings.Saved.Count);
        Assert.Equal(BookingLimit.Bookings * 2, _site.Emails.Sent.Count);
    }

    [Fact]
    public async Task Booking_saves_the_stored_name_when_the_form_sends_a_name_and_price()
    {
        var response = await BookAsync(
            FakePhotographer.Second,
            ("EventTypeId", $"{FakeEventType.Baptism.Id}"),
            ("EventType", "Made up"),
            ("Name", "Made up"),
            ("Price", "1"));

        Visitor.AssertRedirect("/BookingConfirmed", response);
        var saved = Assert.Single(_site.NewBookings.Saved);
        Assert.Equal("Baptism", saved.EventType);
        Assert.Equal(1234.50m, saved.Price);
        Assert.Contains("Event type: Baptism (₱1,234.50)", await _visitor.GetPageAsync("/BookingConfirmed"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a number")]
    public async Task Booking_is_refused_when_no_event_type_is_chosen(string eventTypeId)
    {
        var refused = await Visitor.ReadPageAsync(
            await BookAsync(FakePhotographer.Second, ("EventTypeId", eventTypeId)));

        Assert.Contains("Choose an event type.</span>", refused);
        AssertPopupIsClosed(refused);
        Assert.Empty(_site.NewBookings.Saved);
    }

    [Fact]
    public async Task Booking_is_refused_when_the_event_type_is_another_photographers()
    {
        var refused = await Visitor.ReadPageAsync(
            await BookAsync(FakePhotographer.Second, ("EventTypeId", $"{FakeEventType.ThirdsWedding.Id}")));

        Assert.Contains(
            "That event type isn’t available with this photographer. Please choose another one.</span>", refused);
        Assert.Equal(_secondsOptions, Html.GetOptions(refused, EventTypes));
        AssertPopupIsClosed(refused);
        Assert.Empty(_site.NewBookings.Saved);
    }

    [Fact]
    public async Task Event_type_stays_chosen_when_the_booking_is_refused()
    {
        var page = await GetLinkedPageAsync();

        var refused = await Visitor.ReadPageAsync(await _visitor.SubmitAsync(
            page, Html.GetFormAddress(page), ("EventTypeId", $"{FakeEventType.Baptism.Id}")));

        Assert.Contains("Your booking isn’t saved yet", refused);
        Assert.Contains(SelectedBaptism, refused);
    }

    [Fact]
    public async Task Event_type_error_is_repeated_in_the_popup_when_a_detail_has_an_error_too()
    {
        var page = await GetLinkedPageAsync();

        var refused = await Visitor.ReadPageAsync(await _visitor.SubmitAsync(page, Html.GetFormAddress(page)));

        AssertPopupIsOpen(refused);
        Assert.Matches("<div id=\"choice-errors\".*?<li>Choose an event type.</li>.*?</div>", refused.ReplaceLineEndings(""));
    }

    private static IEnumerable<string> GetOfferedTimes(string page) =>
        Regex.Matches(page, "<input type=\"radio\" id=\"from-([^\"]+)\"").Select(match => match.Groups[1].Value);

    private async Task<string> ShowTimesAsync(
        FakePhotographer photographer, FakeEventType eventType, params (string Name, string Value)[] choices) =>
        await Visitor.ReadPageAsync(await _visitor.SubmitAsync(
            await _visitor.GetPageAsync("/Book"),
            "/Book?handler=Months",
            [("PhotographerId", $"{photographer.Id}"), ("EventTypeId", $"{eventType.Id}"), .. choices]));

    /// <summary>Submits a booking that is valid once it has the event type it needs.</summary>
    private async Task<HttpResponseMessage> BookAsync(
        FakePhotographer photographer, params (string Name, string Value)[] eventType) =>
        await _visitor.SubmitAsync(
            await _visitor.GetPageAsync("/Book"),
            "/Book",
            [
                ("PhotographerId", $"{photographer.Id}"),
                ("date", "2026-06-16"),
                ("from", "10:00"),
                ("FirstName", "Test"),
                ("LastName", "Visitor"),
                ("Email", "visitor@example.com"),
                .. eventType
            ]);

    private static void AssertPopupIsOpen(string page) =>
        Assert.Matches("<dialog id=\"details\"[^>]* open=\"open\"", page);

    private static void AssertPopupIsClosed(string page) =>
        Assert.DoesNotMatch("<dialog id=\"details\"[^>]* open=\"open\"", page);

    private Task<string> GetLinkedPageAsync() =>
        GetPageAsync(_site.Links.Create(LinkKind.Photographer, FakePhotographer.Second.Id));

    private Task<string> GetPageAsync(string token) => _visitor.GetPageAsync($"/Book?photographerId={token}");

    private static void AssertLocked(string page)
    {
        Assert.Contains(LockedHeading, page);
        Assert.DoesNotContain(Selector, page);
        Assert.DoesNotContain(Notice, page);
    }

    private static void AssertOpenWithNotice(string page)
    {
        Assert.Contains(OpenHeading, page);
        Assert.Contains(Selector, page);
        Assert.Contains(Notice, page);
    }
}
