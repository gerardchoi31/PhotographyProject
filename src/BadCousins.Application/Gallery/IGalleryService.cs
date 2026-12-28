namespace BadCousins.Application.Gallery;

public interface IGalleryService
{
    Task<IReadOnlyList<GalleryPicture>> GetPicturesAsync(CancellationToken cancellationToken);

    /// <summary>Returns null when the picture is missing or is not a supported image.</summary>
    Task<PictureImage?> GetImageAsync(int pictureId, CancellationToken cancellationToken);
}
