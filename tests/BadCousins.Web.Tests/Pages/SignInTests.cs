using System.Net;
using BadCousins.Application.Accounts;
using BadCousins.Web.Links;
using BadCousins.Web.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Web.Tests.Pages;

public sealed class SignInTests : IDisposable
{
    private readonly TestSite _site = new();
    private readonly Visitor _visitor;

    public SignInTests() => _visitor = _site.CreateVisitor();

    public void Dispose() => _site.Dispose();

    [Fact]
    public async Task SignIn_opens_the_bookings_when_the_password_is_right()
    {
        Visitor.AssertRedirect("/Bookings", await _visitor.SignInAsync(FakePhotographer.Second));

        Assert.Contains("<span>Second Tester</span>", await _visitor.GetPageAsync("/Bookings"));
    }

    [Fact]
    public async Task SignIn_is_refused_when_the_password_is_wrong()
    {
        var response = await _visitor.SignInAsync(FakePhotographer.Second, password: "another made up password");

        Assert.Contains("We couldn’t sign you in.", await Visitor.ReadPageAsync(response));
        Visitor.AssertSentToSignIn("/Bookings", await _visitor.GetAsync("/Bookings"));
    }

    [Fact]
    public async Task SignIn_is_refused_when_the_antiforgery_token_is_missing()
    {
        var response = await _visitor.PostAsync(
            "/SignIn", ("Email", FakePhotographer.Second.Email), ("Password", FakePhotographer.Password));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Visitor.AssertSentToSignIn("/Bookings", await _visitor.GetAsync("/Bookings"));
    }

    [Fact]
    public async Task SignIn_returns_to_the_page_with_a_token_that_needed_it()
    {
        var token = _site.Links.Create(
            LinkKind.Booking, FakePhotographerBookingRepository.SecondPhotographersBookingId);
        var address = $"/CancelBooking/{token}";
        var signIn = (await _visitor.GetAsync(address)).Headers.Location!.PathAndQuery;

        Visitor.AssertRedirect(address, await _visitor.SignInAsync(FakePhotographer.Second, signIn));

        Assert.Contains("Cancel this booking?</h1>", await _visitor.GetPageAsync(address));
    }

    [Theory]
    [InlineData("https://elsewhere.example/")]
    [InlineData("//elsewhere.example/")]
    [InlineData("/\\elsewhere.example/")]
    public async Task SignIn_opens_the_bookings_when_the_return_address_is_on_another_site(string returnUrl)
    {
        var response = await _visitor.SignInAsync(
            FakePhotographer.Second, $"/SignIn?ReturnUrl={Uri.EscapeDataString(returnUrl)}");

        Visitor.AssertRedirect("/Bookings", response);
    }

    [Fact]
    public async Task Temporary_password_must_be_changed_before_the_bookings_open()
    {
        const string Chosen = "my own made up words";
        Visitor.AssertRedirect(
            "/ChangePassword", await _visitor.SignInAsync(FakePhotographer.WithTemporaryPassword));
        Visitor.AssertRedirect("/ChangePassword?ReturnUrl=%2FBookings", await _visitor.GetAsync("/Bookings"));

        var changed = await _visitor.SubmitAsync(
            await _visitor.GetPageAsync("/ChangePassword"),
            "/ChangePassword",
            ("CurrentPassword", FakePhotographer.Password),
            ("NewPassword", Chosen),
            ("ConfirmPassword", Chosen));

        Visitor.AssertRedirect("/Bookings", changed);
        Assert.Contains("Your bookings</h1>", await _visitor.GetPageAsync("/Bookings"));
    }

    [Fact]
    public async Task Session_ends_when_the_password_is_reset()
    {
        await _visitor.SignInAsync(FakePhotographer.Second);
        await _visitor.GetPageAsync("/Bookings");

        await _site.Services.GetRequiredService<IAccountRepository>().SavePasswordAsync(
            FakePhotographer.Second.Id, "another hash", mustChangePassword: false, CancellationToken.None);

        Visitor.AssertSentToSignIn("/Bookings", await _visitor.GetAsync("/Bookings"));
    }
}
