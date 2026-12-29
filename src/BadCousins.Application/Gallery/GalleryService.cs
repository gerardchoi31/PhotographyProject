using Microsoft.Extensions.Options;

namespace BadCousins.Application.Gallery;

internal sealed class GalleryService(IPictureRepository pictures, IOptions<GalleryOptions> options)
    : IGalleryService
{
    public async Task<IReadOnlyList<GalleryPhotographer>> GetPhotographersAsync(CancellationToken cancellationToken)
    {
        var listed = await pictures.ListExceptPhotographerAsync(
            options.Value.ExcludedPhotographerId, cancellationToken);

        // Grouped by ID, because two photographers can have the same name.
        return listed
            .GroupBy(picture => picture.PhotographerId)
            .Select(group => new GalleryPhotographer(
                group.Key,
                group.First().PhotographerName,
                FacebookAddress.Parse(group.First().PhotographerFacebook),
                Clean(group.First().PhotographerLocation),
                group.ToList()))
            .ToList();
    }

    public async Task<PictureImage?> GetImageAsync(int pictureId, CancellationToken cancellationToken)
    {
        var content = await pictures.FindImageDataAsync(pictureId, cancellationToken);
        var contentType = content is null ? null : ImageContentType.Detect(content);

        return contentType is null ? null : new PictureImage(content!, contentType);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
