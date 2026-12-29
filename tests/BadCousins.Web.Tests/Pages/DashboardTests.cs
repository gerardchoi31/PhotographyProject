using System.Net;

namespace BadCousins.Web.Tests.Pages;

public sealed class DashboardTests : IDisposable
{
    private const string LocationLabel = "<p><span class=\"visually-hidden\">Location: </span>";

    private readonly TestSite _site = new();
    private readonly Visitor _visitor;

    public DashboardTests() => _visitor = _site.CreateVisitor();

    public void Dispose() => _site.Dispose();

    [Fact]
    public async Task Addresses_hold_no_plain_ids()
    {
        var parts = Html.GetAddresses(await _visitor.GetPageAsync("/"))
            .SelectMany(address => address.Split('/', '?', '&', '=', '#'));

        Assert.DoesNotContain(parts, part => int.TryParse(part, out _));
    }

    [Fact]
    public async Task Picture_and_booking_links_work()
    {
        var page = await _visitor.GetPageAsync("/");
        var picture = Html.GetAddress(page, link => link.StartsWith("/pictures/", StringComparison.Ordinal));
        var book = Html.GetAddress(page, link => link.StartsWith("/Book?", StringComparison.Ordinal));

        Assert.Equal(HttpStatusCode.OK, (await _visitor.GetAsync(picture)).StatusCode);
        Assert.Contains("Book a shoot with Second Tester</h1>", await _visitor.GetPageAsync(book));
    }

    [Fact]
    public async Task Location_is_shown_when_the_photographer_has_one()
    {
        _site.Pictures.Location = "Example City";

        Assert.Contains($"{LocationLabel}Example City</p>", await _visitor.GetPageAsync("/"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Location_is_left_out_when_the_photographer_has_none(string? stored)
    {
        _site.Pictures.Location = stored;

        var caption = (await _visitor.GetPageAsync("/")).Split("figcaption>")[1];

        Assert.Contains("Second Tester", caption);
        Assert.DoesNotContain("<p>", caption);
    }

    [Fact]
    public async Task Location_is_encoded_when_it_holds_html()
    {
        _site.Pictures.Location = "<b>Example</b> & City";

        // Read as it was sent, because GetPageAsync undoes the encoding.
        var page = await (await _visitor.GetAsync("/")).Content.ReadAsStringAsync();

        Assert.Contains($"{LocationLabel}&lt;b&gt;Example&lt;/b&gt; &amp; City</p>", page);
    }
}
