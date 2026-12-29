using System.Net;
using BadCousins.Web.Links;
using BadCousins.Web.Tests.Fakes;
using BadCousins.Web.Tests.Links;

namespace BadCousins.Web.Tests.Pages;

public sealed class BookingsTests : IAsyncLifetime
{
    private const int OwnBookingId = FakePhotographerBookingRepository.SecondPhotographersBookingId;
    private const int OtherBookingId = FakePhotographerBookingRepository.ThirdPhotographersBookingId;

    private readonly TestSite _site = new();
    private readonly Visitor _photographer;

    public BookingsTests() => _photographer = _site.CreateVisitor();

    public Task InitializeAsync() => _photographer.SignInAsync(FakePhotographer.Second);

    public async Task DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Photographer_sees_only_their_own_bookings()
    {
        var page = await _photographer.GetPageAsync("/Bookings");

        Assert.Contains("Visitor Two", page);
        Assert.Contains("<span>Wedding (₱30,000)</span>", page);
        Assert.DoesNotContain("Visitor Three", page);
        Assert.DoesNotContain("visitor-three@example.com", page);
    }

    [Fact]
    public async Task Approve_marks_the_booking_and_emails_the_customer_when_it_is_the_photographers_own()
    {
        var page = await _photographer.GetPageAsync("/Bookings");
        var approve = Html.GetAddress(page, link => link.Contains("handler=Approve", StringComparison.Ordinal));

        Visitor.AssertRedirect("/Bookings", await _photographer.SubmitAsync(page, approve));

        Assert.Equal(FakeTimeProvider.Now, _site.Bookings[OwnBookingId].ApprovedAt);
        var email = Assert.Single(_site.Emails.Sent);
        Assert.Equal("visitor-two@example.com", email.To);
        Assert.Contains("Reservation fee: ₱1,500\r\n", email.Body);
        Assert.Contains($"Account name: Account {FakePhotographer.Second.Id}\r\n", email.Body);
        Assert.Single(email.Html!.Images);
        var approved = await _photographer.GetPageAsync("/Bookings");
        Assert.Contains("Approved: Visitor Two", approved);
        Assert.Contains("<span>Approved 15 June 2026</span>", approved);
    }

    [Fact]
    public async Task Approve_finds_nothing_when_the_booking_is_another_photographers()
    {
        var response = await ApproveAsync(_site.Links.Create(LinkKind.Booking, OtherBookingId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertNothingChanged();
    }

    [Theory]
    [InlineData(BadToken.PlainNumber)]
    [InlineData(BadToken.Altered)]
    [InlineData(BadToken.WrongKind)]
    public async Task Approve_finds_nothing_when_the_token_is_bad(BadToken problem)
    {
        var response = await ApproveAsync(_site.Links.CreateBad(problem, LinkKind.Booking, OwnBookingId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertNothingChanged();
    }

    [Fact]
    public async Task Approve_is_refused_when_the_antiforgery_token_is_missing()
    {
        var response = await _photographer.PostAsync(
            GetApproveAddress(_site.Links.Create(LinkKind.Booking, OwnBookingId)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertNothingChanged();
    }

    private async Task<HttpResponseMessage> ApproveAsync(string token) =>
        await _photographer.SubmitAsync(await _photographer.GetPageAsync("/Bookings"), GetApproveAddress(token));

    private static string GetApproveAddress(string token) => $"/Bookings?handler=Approve&token={token}";

    private void AssertNothingChanged()
    {
        Assert.Null(_site.Bookings[OwnBookingId].ApprovedAt);
        Assert.Null(_site.Bookings[OtherBookingId].ApprovedAt);
        Assert.Empty(_site.Emails.Sent);
    }
}
