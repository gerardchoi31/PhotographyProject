using System.Globalization;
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

    private async Task AssertBookingIsSavedAsync(Visitor visitor)
    {
        var page = await visitor.GetPageAsync("/Book");

        var response = await visitor.SubmitAsync(
            page,
            Html.GetFormAddress(page),
            ("PhotographerId", $"{FakePhotographer.Second.Id}"),
            ("date", "2026-06-16"),
            ("from", "10:00"),
            ("to", "12:00"),
            ("FirstName", "Test"),
            ("LastName", "Visitor"),
            ("Email", "visitor@example.com"));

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
