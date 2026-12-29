using System.Net;
using BadCousins.Application.Booking;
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
    public async Task Upcoming_bookings_are_a_table_with_those_waiting_for_approval_first()
    {
        var own = _site.Bookings[OwnBookingId];
        AddOwn(own with { Id = 20, CustomerName = "Later Waiting", Date = own.Date.AddDays(1) });
        AddOwn(own with { Id = 21, CustomerName = "Earlier Approved", From = new(8, 0), ApprovedAt = FakeTimeProvider.Now });
        AddOwn(own with { Id = 22, CustomerName = "Started Unapproved", Date = FakeTimeProvider.Today });

        var page = await _photographer.GetPageAsync("/Bookings");

        Assert.Contains("Waiting for your approval first, then the rest. Earliest first.", page);
        Assert.Contains("<th scope=\"col\">When</th>", page);
        Assert.Collection(
            Html.GetRows(page),
            row => AssertWaiting("Visitor Two", row),
            row => AssertWaiting("Later Waiting", row),
            row => AssertDecided("Started Unapproved", ["Not approved", "Already started"], row),
            row => AssertDecided("Earlier Approved", ["Approved 15 June 2026", ">Cancel<"], row));
    }

    [Theory]
    [InlineData("/Bookings?past=true", "Past Visitor", "Not approved")]
    [InlineData("/Bookings?cancelled=true", "Cancelled Visitor", "Cancelled Mon 15 June 2026")]
    public async Task Other_bookings_are_a_table_with_nothing_to_approve_or_cancel(
        string address, string customerName, string status)
    {
        var own = _site.Bookings[OwnBookingId];
        AddOwn(own with { Id = 20, CustomerName = "Past Visitor", Date = FakeTimeProvider.Today.AddDays(-1) });
        AddOwn(own with { Id = 21, CustomerName = "Cancelled Visitor", CancelledAt = FakeTimeProvider.Now });

        var row = Assert.Single(Html.GetRows(await _photographer.GetPageAsync(address)));

        AssertDecided(customerName, [status], row);
        Assert.DoesNotContain(">Cancel<", row);
    }

    [Fact]
    public async Task Customer_contact_details_are_labelled_or_said_to_be_missing()
    {
        var own = _site.Bookings[OwnBookingId];
        AddOwn(own with { Id = 20, Date = own.Date.AddDays(1), CustomerEmail = null, CustomerPhone = "0900 000 0000" });

        var page = await _photographer.GetPageAsync("/Bookings");

        Assert.Collection(
            Html.GetRows(page),
            row =>
            {
                Assert.Contains("<span><b>Email:</b> visitor-two@example.com</span>", row);
                Assert.Contains("<span>No phone</span>", row);
            },
            row =>
            {
                Assert.Contains("<span>No email</span>", row);
                Assert.Contains("<span><b>Phone:</b> 0900 000 0000</span>", row);
            });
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

    private void AddOwn(PhotographerBooking booking) => _site.Bookings.Add(FakePhotographer.Second.Id, booking);

    private static void AssertWaiting(string customerName, string row)
    {
        Assert.Contains($"<strong>{customerName}</strong>", row);
        Assert.Contains("Waiting for your approval", row);
        Assert.Contains(">Approve<", row);
        Assert.Contains(">Cancel<", row);
    }

    private static void AssertDecided(string customerName, IEnumerable<string> statuses, string row)
    {
        Assert.Contains($"<strong>{customerName}</strong>", row);
        Assert.All(statuses, status => Assert.Contains(status, row));
        Assert.DoesNotContain("Waiting for your approval", row);
        Assert.DoesNotContain(">Approve<", row);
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
