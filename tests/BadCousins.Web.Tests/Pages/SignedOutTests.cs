using BadCousins.Web.Links;
using BadCousins.Web.Tests.Fakes;

namespace BadCousins.Web.Tests.Pages;

public sealed class SignedOutTests : IDisposable
{
    private const int BookingId = FakePhotographerBookingRepository.SecondPhotographersBookingId;

    private readonly TestSite _site = new();
    private readonly Visitor _visitor;
    private readonly string _token;

    public SignedOutTests()
    {
        _visitor = _site.CreateVisitor();
        _token = _site.Links.Create(LinkKind.Booking, BookingId);
    }

    public void Dispose() => _site.Dispose();

    [Theory]
    [InlineData("/Bookings")]
    [InlineData("/ChangePassword")]
    [InlineData("/CancelBooking/{token}")]
    public async Task Page_goes_to_sign_in_when_signed_out(string page)
    {
        var address = page.Replace("{token}", _token);

        Visitor.AssertSentToSignIn(address, await _visitor.GetAsync(address));
    }

    // The antiforgery token is a valid one, so only the missing sign-in can stop the change.
    [Theory]
    [InlineData("/Bookings?handler=Approve&token={token}")]
    [InlineData("/CancelBooking/{token}")]
    public async Task Booking_is_unchanged_when_signed_out(string form)
    {
        var address = form.Replace("{token}", _token);
        var before = _site.Bookings[BookingId];

        var response = await _visitor.SubmitAsync(await _visitor.GetPageAsync("/SignIn"), address);

        Visitor.AssertSentToSignIn(address, response);
        Assert.Equal(before, _site.Bookings[BookingId]);
        Assert.Empty(_site.Emails.Sent);
    }
}
