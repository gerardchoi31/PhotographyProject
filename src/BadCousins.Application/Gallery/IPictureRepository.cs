namespace BadCousins.Application.Gallery;

public interface IPictureRepository
{
    /// <summary>Lists pictures that have a stored image, without loading the image bytes.</summary>
    Task<IReadOnlyList<GalleryPicture>> ListExceptPhotographerAsync(
        int photographerId, CancellationToken cancellationToken);

    Task<byte[]?> FindImageDataAsync(int pictureId, CancellationToken cancellationToken);
}
