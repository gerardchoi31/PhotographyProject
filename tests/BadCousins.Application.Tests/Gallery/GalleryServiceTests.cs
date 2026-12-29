using BadCousins.Application.Gallery;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Tests.Gallery;

public sealed class GalleryServiceTests
{
    private readonly FakePictureRepository _repository = new();
    private readonly GalleryService _service;

    public GalleryServiceTests() =>
        _service = new GalleryService(
            _repository, Options.Create(new GalleryOptions { ExcludedPhotographerId = 7 }));

    [Fact]
    public async Task GetPhotographers_excludes_the_configured_photographer()
    {
        await _service.GetPhotographersAsync(CancellationToken.None);

        Assert.Equal(7, _repository.ExcludedPhotographerId);
    }

    [Fact]
    public async Task GetPhotographers_lists_each_photographer_once_with_all_their_pictures()
    {
        _repository.Pictures =
        [
            new(4, "First", 2, "Same Name", null, null),
            new(6, null, 2, "Same Name", null, null),
            new(5, "Other", 3, "Same Name", null, null)
        ];

        var photographers = await _service.GetPhotographersAsync(CancellationToken.None);

        Assert.Equal([(2, "Same Name"), (3, "Same Name")], photographers.Select(p => (p.Id, p.Name)));
        Assert.Equal([4, 6], photographers[0].Pictures.Select(picture => picture.Id));
        Assert.Equal([5], photographers[1].Pictures.Select(picture => picture.Id));
    }

    [Theory]
    [InlineData("https://www.facebook.com/example.page", "https://www.facebook.com/example.page")]
    [InlineData(" https://facebook.com/example ", "https://facebook.com/example")]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("facebook.com/example", null)]
    [InlineData("http://www.facebook.com/example", null)]
    [InlineData("javascript:alert(1)", null)]
    [InlineData("https://notfacebook.com/example", null)]
    [InlineData("https://facebook.com.example.com/", null)]
    [InlineData("https://www.facebook.com@example.com/", null)]
    public async Task GetPhotographers_links_only_to_facebook_when_an_address_is_stored(string? stored, string? expected)
    {
        _repository.Pictures = [new(4, "First", 2, "Name", stored, null)];

        var photographers = await _service.GetPhotographersAsync(CancellationToken.None);

        Assert.Equal(expected, photographers[0].FacebookUrl?.AbsoluteUri);
    }

    [Theory]
    [InlineData("Example City", "Example City")]
    [InlineData("  Example City ", "Example City")]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    public async Task GetPhotographers_gives_the_trimmed_location_when_one_is_stored(string? stored, string? expected)
    {
        _repository.Pictures = [new(4, "First", 2, "Name", null, stored)];

        var photographers = await _service.GetPhotographersAsync(CancellationToken.None);

        Assert.Equal(expected, photographers[0].Location);
    }

    [Fact]
    public async Task GetPhotographers_returns_an_empty_list_when_there_are_no_pictures() =>
        Assert.Empty(await _service.GetPhotographersAsync(CancellationToken.None));

    [Fact]
    public async Task GetImage_returns_null_when_the_picture_is_missing() =>
        Assert.Null(await _service.GetImageAsync(1, CancellationToken.None));

    [Fact]
    public async Task GetImage_returns_null_when_the_data_is_not_an_image()
    {
        _repository.ImageData = "<script>"u8.ToArray();

        Assert.Null(await _service.GetImageAsync(1, CancellationToken.None));
    }

    [Theory]
    [InlineData("FFD8FFE0", "image/jpeg")]
    [InlineData("89504E470D0A1A0A", "image/png")]
    [InlineData("474946383961", "image/gif")]
    [InlineData("524946460000000057454250", "image/webp")]
    public async Task GetImage_detects_the_content_type(string hex, string expected)
    {
        _repository.ImageData = Convert.FromHexString(hex);

        var image = await _service.GetImageAsync(1, CancellationToken.None);

        Assert.Equal(expected, image?.ContentType);
    }

    private sealed class FakePictureRepository : IPictureRepository
    {
        public IReadOnlyList<GalleryPicture> Pictures { get; set; } = [];
        public byte[]? ImageData { get; set; }
        public int? ExcludedPhotographerId { get; private set; }

        public Task<IReadOnlyList<GalleryPicture>> ListExceptPhotographerAsync(
            int photographerId, CancellationToken cancellationToken)
        {
            ExcludedPhotographerId = photographerId;
            return Task.FromResult(Pictures);
        }

        public Task<byte[]?> FindImageDataAsync(int pictureId, CancellationToken cancellationToken) =>
            Task.FromResult(ImageData);
    }
}
