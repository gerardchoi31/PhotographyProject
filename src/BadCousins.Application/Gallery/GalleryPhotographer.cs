namespace BadCousins.Application.Gallery;

/// <summary>
/// FacebookUrl is null when there is no address, or the stored one is not safe to link to.
/// Location is null when there is none to show.
/// </summary>
public sealed record GalleryPhotographer(
    int Id, string Name, Uri? FacebookUrl, string? Location, IReadOnlyList<GalleryPicture> Pictures);
