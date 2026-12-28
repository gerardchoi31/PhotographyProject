namespace BadCousins.Application.Gallery;

/// <summary>FacebookUrl is null when there is no address, or the stored one is not safe to link to.</summary>
public sealed record GalleryPhotographer(
    int Id, string Name, Uri? FacebookUrl, IReadOnlyList<GalleryPicture> Pictures);
