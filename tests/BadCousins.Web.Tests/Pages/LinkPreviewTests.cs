using BadCousins.Web.Links;
using BadCousins.Web.Tests.Fakes;

namespace BadCousins.Web.Tests.Pages;

public sealed class LinkPreviewTests : IDisposable
{
    private const string NotListed = "<meta name=\"robots\" content=\"noindex\" />";

    private readonly TestSite _site = new();
    private readonly Visitor _visitor;

    public LinkPreviewTests() => _visitor = _site.CreateVisitor();

    public void Dispose() => _site.Dispose();

    [Fact]
    public async Task Home_page_has_a_description_and_whole_addresses()
    {
        var page = await _visitor.GetPageAsync("/?utm_source=example");

        Assert.Contains("<meta name=\"description\" content=\"Founded by a crew of cousins", page);
        Assert.Contains("<link rel=\"canonical\" href=\"http://localhost/\" />", page);
        AssertHas(page, "og:title", "Bad Cousins Photography");
        AssertHas(page, "og:url", "http://localhost/");
        AssertHas(page, "og:image", "http://localhost/images/bad-cousins-logo.jpg");
        Assert.DoesNotContain(NotListed, page);
    }

    [Fact]
    public async Task Preview_image_can_be_loaded()
    {
        var response = await _visitor.GetAsync("/images/bad-cousins-logo.jpg");

        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal("image/jpeg", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Booking_page_leaves_choices_out_of_its_address()
    {
        var page = await _visitor.GetPageAsync("/Book?month=9&year=2026");

        Assert.Contains("<link rel=\"canonical\" href=\"http://localhost/Book\" />", page);
        AssertHas(page, "og:title", "Book a shoot | Bad Cousins Photography");
        AssertHas(page, "og:url", "http://localhost/Book");
    }

    [Fact]
    public async Task Shared_booking_link_names_the_photographer_and_stays_locked_to_them()
    {
        var token = _site.Links.Create(LinkKind.Photographer, FakePhotographer.Second.Id);

        var page = await _visitor.GetPageAsync($"/Book?photographerId={token}&month=9&year=2026");

        // The token differs every time, so search engines get the address without it.
        Assert.Contains("<link rel=\"canonical\" href=\"http://localhost/Book\" />", page);
        AssertHas(page, "og:title", "Book a shoot with Second Tester | Bad Cousins Photography");
        AssertHas(page, "og:url", $"http://localhost/Book?photographerId={token}");
    }

    [Fact]
    public async Task Sign_in_page_is_not_listed() => AssertNotListed(await _visitor.GetPageAsync("/SignIn"));

    [Theory]
    [InlineData("/Bookings")]
    [InlineData("/ChangePassword")]
    [InlineData("/CancelBooking/{token}")]
    public async Task Photographers_pages_are_not_listed(string page)
    {
        await _visitor.SignInAsync(FakePhotographer.Second);
        var token = _site.Links.Create(
            LinkKind.Booking, FakePhotographerBookingRepository.SecondPhotographersBookingId);

        AssertNotListed(await _visitor.GetPageAsync(page.Replace("{token}", token)));
    }

    private static void AssertHas(string page, string property, string content) =>
        Assert.Contains($"<meta property=\"{property}\" content=\"{content}\" />", page);

    private static void AssertNotListed(string page)
    {
        Assert.Contains(NotListed, page);
        Assert.DoesNotContain("og:", page);
    }
}
