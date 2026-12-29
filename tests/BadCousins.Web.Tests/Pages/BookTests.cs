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
            ("to", "12:00"),
            ("FirstName", "Test"),
            ("LastName", "Visitor"),
            ("Email", "visitor@example.com"));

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
