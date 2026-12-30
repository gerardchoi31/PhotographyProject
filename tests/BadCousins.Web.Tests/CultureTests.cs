using System.Globalization;
using BadCousins.Web.Links;
using BadCousins.Web.Tests.Fakes;

namespace BadCousins.Web.Tests;

/// <summary>
/// Checks that the server's culture changes nothing. Thai, Saudi and Persian calendars count years differently.
/// Each culture is set inside an async test, so it ends with that test and no other test sees it.
/// </summary>
public sealed class CultureTests : IDisposable
{
    private readonly TestSite _site = new();

    public void Dispose() => _site.Dispose();

    [Theory]
    [InlineData("en-PH")]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    [InlineData("fa-IR")]
    public async Task Booking_is_saved_whatever_the_servers_culture_is(string culture)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

        await AssertBookingIsSavedAsync(_site.CreateVisitor());
    }

    [Theory]
    [InlineData("en-PH")]
    [InlineData("th-TH")]
    public async Task Booking_is_saved_when_the_browser_asks_for_another_culture(string serverCulture)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(serverCulture);

        await AssertBookingIsSavedAsync(_site.CreateVisitor(acceptLanguage: "th-TH"));
    }

    [Theory]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    [InlineData("fa-IR")]
    [InlineData("de-DE")]
    public async Task Prices_look_the_same_whatever_the_servers_culture_is(string culture)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        var visitor = _site.CreateVisitor();

        var page = await visitor.GetPageAsync(
            $"/Book?photographerId={_site.Links.Create(LinkKind.Photographer, FakePhotographer.Second.Id)}");

        Assert.Contains(">Wedding (₱30,000), 2 hours</option>", page);
        Assert.Contains(">Baptism (₱1,234.50), 3 hours</option>", page);

        var home = await visitor.GetPageAsync("/");

        Assert.Matches(@"<td>\s*<span>₱30,000</span>\s*<span class=""faq-length"">2 hours</span>", home);
        Assert.Matches(@"<td>\s*<span>₱1,234\.50</span>\s*<span class=""faq-length"">3 hours</span>", home);
        Assert.Contains("<p>Yes, ₱1,500.</p>", home);
    }

    private async Task AssertBookingIsSavedAsync(Visitor visitor)
    {
        var page = await visitor.GetPageAsync("/Book");

        var response = await visitor.SubmitAsync(
            page,
            Html.GetFormAddress(page),
            ("PhotographerId", $"{FakePhotographer.Second.Id}"),
            ("date", "2026-06-16"),
            ("from", "10:00"),
            ("FirstName", "Test"),
            ("LastName", "Visitor"),
            ("Email", "visitor@example.com"),
            ("EventTypeId", $"{FakeEventType.Wedding.Id}"));

        Visitor.AssertRedirect("/BookingConfirmed", response);
        var booking = Assert.Single(_site.NewBookings.Saved);
        Assert.Equal(new DateOnly(2026, 6, 16), booking.Date);
        Assert.Equal(new TimeOnly(10, 0), booking.From);
        Assert.Equal(new TimeOnly(12, 0), booking.To);
        Assert.Contains(
            "Tuesday 16 June 2026, 10:00 AM to 12:00 PM, with Second Tester.",
            await visitor.GetPageAsync("/BookingConfirmed"));
    }
}
