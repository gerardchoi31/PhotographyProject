using Microsoft.Extensions.Options;

namespace BadCousins.Application.Gallery;

internal sealed class GalleryService(IPictureRepository pictures, IOptions<GalleryOptions> options)
    : IGalleryService
{
    public Task<IReadOnlyList<GalleryPicture>> GetPicturesAsync(CancellationToken cancellationToken) =>
        pictures.ListExceptPhotographerAsync(options.Value.ExcludedPhotographerId, cancellationToken);

    public async Task<PictureImage?> GetImageAsync(int pictureId, CancellationToken cancellationToken)
    {
        var content = await pictures.FindImageDataAsync(pictureId, cancellationToken);
        var contentType = content is null ? null : ImageContentType.Detect(content);

        return contentType is null ? null : new PictureImage(content!, contentType);
    }
}
