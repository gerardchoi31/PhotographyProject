using System.Net;
using BadCousins.Web.Links;
using BadCousins.Web.Tests.Fakes;
using BadCousins.Web.Tests.Links;

namespace BadCousins.Web.Tests.Endpoints;

public sealed class PictureEndpointsTests : IDisposable
{
    private readonly TestSite _site = new();
    private readonly Visitor _visitor;

    public PictureEndpointsTests() => _visitor = _site.CreateVisitor();

    public void Dispose() => _site.Dispose();

    [Fact]
    public async Task Picture_is_sent_once_and_then_only_confirmed_when_it_is_unchanged()
    {
        var address = $"/pictures/{_site.Links.Create(LinkKind.Picture, FakePictureRepository.PictureId)}";

        var first = await _visitor.GetAsync(address);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("image/png", first.Content.Headers.ContentType?.MediaType);
        Assert.Equal(FakePictureRepository.Image, await first.Content.ReadAsByteArrayAsync());
        Assert.True(first.Headers.CacheControl?.NoCache);
        Assert.NotNull(first.Headers.ETag);

        using var again = new HttpRequestMessage(HttpMethod.Get, address);
        again.Headers.IfNoneMatch.Add(first.Headers.ETag);
        var second = await _visitor.SendAsync(again);

        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
        Assert.Empty(await second.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData(BadToken.PlainNumber)]
    [InlineData(BadToken.Altered)]
    [InlineData(BadToken.WrongKind)]
    public async Task Picture_is_not_found_when_the_token_is_bad(BadToken problem)
    {
        var token = _site.Links.CreateBad(problem, LinkKind.Picture, FakePictureRepository.PictureId);

        Assert.Equal(HttpStatusCode.NotFound, (await _visitor.GetAsync($"/pictures/{token}")).StatusCode);
    }

    [Fact]
    public async Task Picture_is_not_found_when_it_does_not_exist()
    {
        var token = _site.Links.Create(LinkKind.Picture, 99);

        Assert.Equal(HttpStatusCode.NotFound, (await _visitor.GetAsync($"/pictures/{token}")).StatusCode);
    }
}
