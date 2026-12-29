using System.Net;
using BadCousins.Web.Links;
using BadCousins.Web.Tests.Fakes;
using BadCousins.Web.Tests.Links;

namespace BadCousins.Web.Tests.Pages;

public sealed class CancelBookingTests : IAsyncLifetime
{
    private const int OwnBookingId = FakePhotographerBookingRepository.SecondPhotographersBookingId;
    private const int OtherBookingId = FakePhotographerBookingRepository.ThirdPhotographersBookingId;

    private readonly TestSite _site = new();
    private readonly Visitor _photographer;

    public CancelBookingTests() => _photographer = _site.CreateVisitor();

    public Task InitializeAsync() => _photographer.SignInAsync(FakePhotographer.Second);

    public async Task DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Cancel_marks_the_booking_and_emails_the_customer_when_it_is_the_photographers_own()
    {
        var address = Html.GetAddress(await _photographer.GetPageAsync("/Bookings"), IsCancelAddress);
        var page = await _photographer.GetPageAsync(address);
        Assert.Contains("Cancel this booking?</h1>", page);
        AssertNothingChanged();

        Visitor.AssertRedirect(
            address, await _photographer.SubmitAsync(page, Html.GetAddress(page, IsCancelAddress)));

        Assert.Equal(FakeTimeProvider.Now, _site.Bookings[OwnBookingId].CancelledAt);
        Assert.Equal("visitor-two@example.com", Assert.Single(_site.Emails.Sent).To);
        var cancelled = await _photographer.GetPageAsync(address);
        Assert.Contains("This booking is cancelled</h1>", cancelled);
        Assert.Contains("The mail server accepted an email", cancelled);
    }

    [Fact]
    public async Task Cancel_finds_nothing_when_the_booking_is_another_photographers() =>
        await AssertNotFoundAsync(_site.Links.Create(LinkKind.Booking, OtherBookingId));

    [Theory]
    [InlineData(BadToken.PlainNumber)]
    [InlineData(BadToken.Altered)]
    [InlineData(BadToken.WrongKind)]
    public async Task Cancel_finds_nothing_when_the_token_is_bad(BadToken problem) =>
        await AssertNotFoundAsync(_site.Links.CreateBad(problem, LinkKind.Booking, OwnBookingId));

    [Fact]
    public async Task Cancel_is_refused_when_the_antiforgery_token_is_missing()
    {
        var response = await _photographer.PostAsync(
            $"/CancelBooking/{_site.Links.Create(LinkKind.Booking, OwnBookingId)}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertNothingChanged();
    }

    private static bool IsCancelAddress(string link) => link.StartsWith("/CancelBooking/", StringComparison.Ordinal);

    private async Task AssertNotFoundAsync(string token)
    {
        var address = $"/CancelBooking/{token}";
        var page = await _photographer.GetPageAsync("/Bookings");

        Assert.Equal(HttpStatusCode.NotFound, (await _photographer.GetAsync(address)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _photographer.SubmitAsync(page, address)).StatusCode);
        AssertNothingChanged();
    }

    private void AssertNothingChanged()
    {
        Assert.Null(_site.Bookings[OwnBookingId].CancelledAt);
        Assert.Null(_site.Bookings[OtherBookingId].CancelledAt);
        Assert.Empty(_site.Emails.Sent);
    }
}
