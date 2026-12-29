using BadCousins.Application.Gallery;
using Microsoft.Extensions.DependencyInjection;

namespace BadCousins.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class PictureRepositoryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly byte[] _image = [1, 2, 3];

    private readonly TestDatabase _database = fixture.Database;
    private readonly TestRows _rows = new(fixture.Database);
    private readonly AsyncServiceScope _scope = fixture.Database.CreateScope();

    private IPictureRepository Repository => _scope.ServiceProvider.GetRequiredService<IPictureRepository>();

    public Task InitializeAsync() => _database.EmptyAsync();

    public async Task DisposeAsync() => await _scope.DisposeAsync();

    [Fact]
    public async Task List_leaves_out_the_excluded_photographer_and_orders_by_photographer_then_picture()
    {
        var first = await _rows.AddPhotographerAsync(
            "First", "Tester", facebook: "https://www.facebook.com/example", location: "Example City");
        var excluded = await _rows.AddPhotographerAsync();
        var last = await _rows.AddPhotographerAsync("Last", "Tester");
        var lastsPicture = await _rows.AddPictureAsync(last, _image);
        var firstsPicture = await _rows.AddPictureAsync(first, _image, "Example title");
        await _rows.AddPictureAsync(excluded, _image);
        var firstsSecondPicture = await _rows.AddPictureAsync(first, _image);

        Assert.Equal(
            [
                new(firstsPicture, "Example title", first, "First Tester", "https://www.facebook.com/example", "Example City"),
                new(firstsSecondPicture, null, first, "First Tester", "https://www.facebook.com/example", "Example City"),
                new(lastsPicture, null, last, "Last Tester", null, null)
            ],
            await Repository.ListExceptPhotographerAsync(excluded, CancellationToken.None));
    }

    [Fact]
    public async Task List_leaves_out_pictures_without_image_data()
    {
        var photographer = await _rows.AddPhotographerAsync();
        await _rows.AddPictureAsync(photographer, imageData: null);
        var withImage = await _rows.AddPictureAsync(photographer, _image);

        var pictures = await Repository.ListExceptPhotographerAsync(int.MaxValue, CancellationToken.None);

        Assert.Equal(withImage, Assert.Single(pictures).Id);
    }

    [Fact]
    public async Task FindImageData_returns_the_bytes_of_the_given_picture()
    {
        var photographer = await _rows.AddPhotographerAsync();
        var id = await _rows.AddPictureAsync(photographer, _image);
        await _rows.AddPictureAsync(photographer, [4]);

        Assert.Equal(_image, await Repository.FindImageDataAsync(id, CancellationToken.None));
    }

    [Fact]
    public async Task FindImageData_returns_null_when_the_picture_is_missing_or_has_no_image_data()
    {
        var id = await _rows.AddPictureAsync(await _rows.AddPhotographerAsync(), imageData: null);

        Assert.Null(await Repository.FindImageDataAsync(id, CancellationToken.None));
        Assert.Null(await Repository.FindImageDataAsync(int.MaxValue, CancellationToken.None));
    }
}
