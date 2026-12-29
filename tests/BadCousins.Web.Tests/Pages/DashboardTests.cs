using System.Net;

namespace BadCousins.Web.Tests.Pages;

public sealed class DashboardTests : IDisposable
{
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
}
