using BadCousins.Application.Gallery;

namespace BadCousins.Web.Tests.Fakes;

internal sealed class FakePictureRepository : IPictureRepository
{
    public const int PictureId = 7;

    /// <summary>Only the leading bytes that mark a PNG, which is all the site looks at.</summary>
    public static byte[] Image { get; } = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    /// <summary>The stored location of the only photographer listed.</summary>
    public string? Location { get; set; }

    public Task<IReadOnlyList<GalleryPicture>> ListExceptPhotographerAsync(
        int photographerId, CancellationToken cancellationToken)
    {
        var photographer = FakePhotographer.Second;
        return Task.FromResult<IReadOnlyList<GalleryPicture>>(
            [new(PictureId, "Test picture", photographer.Id, photographer.Name, null, Location)]);
    }

    public Task<byte[]?> FindImageDataAsync(int pictureId, CancellationToken cancellationToken) =>
        Task.FromResult(pictureId == PictureId ? Image : null);
}
