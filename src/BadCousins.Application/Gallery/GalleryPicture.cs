namespace BadCousins.Application.Gallery;

/// <summary>
/// PhotographerFacebook is the stored text, not yet checked, so do not use it as a link.
/// PhotographerLocation is also as stored, so it can be blank.
/// </summary>
public sealed record GalleryPicture(
    int Id,
    string? Title,
    int PhotographerId,
    string PhotographerName,
    string? PhotographerFacebook,
    string? PhotographerLocation);
