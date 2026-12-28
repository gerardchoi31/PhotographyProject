namespace BadCousins.Application.Gallery;

public sealed class GalleryOptions
{
    public const string SectionName = "Gallery";

    /// <summary>Photographer whose pictures are left out of the gallery.</summary>
    public int ExcludedPhotographerId { get; set; }
}
