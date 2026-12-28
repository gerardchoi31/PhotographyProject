namespace BadCousins.Application.Gallery;

public sealed record GalleryPhotographer(int Id, string Name, IReadOnlyList<GalleryPicture> Pictures);
