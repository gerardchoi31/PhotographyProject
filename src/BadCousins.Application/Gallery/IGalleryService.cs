namespace BadCousins.Application.Gallery;

public interface IGalleryService
{
    /// <summary>Lists each photographer once, with their pictures. Photographers without pictures are left out.</summary>
    Task<IReadOnlyList<GalleryPhotographer>> GetPhotographersAsync(CancellationToken cancellationToken);

    /// <summary>Returns null when the picture is missing or is not a supported image.</summary>
    Task<PictureImage?> GetImageAsync(int pictureId, CancellationToken cancellationToken);
}
