using BadCousins.Application.Gallery;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Persistence;

internal sealed class PictureRepository(PhotographyDbContext db) : IPictureRepository
{
    public async Task<IReadOnlyList<GalleryPicture>> ListExceptPhotographerAsync(
        int photographerId, CancellationToken cancellationToken) =>
        await db.Pictures
            .AsNoTracking()
            .Where(p => p.PhotographerId != photographerId && p.ImageData != null)
            .OrderBy(p => p.PhotographerId)
            .ThenBy(p => p.Id)
            .Select(p => new GalleryPicture(
                p.Id,
                p.Title,
                p.PhotographerId,
                p.Photographer!.FirstName + " " + p.Photographer.LastName,
                p.Photographer.FacebookAccount,
                p.Photographer.Location))
            .ToListAsync(cancellationToken);

    public Task<byte[]?> FindImageDataAsync(int pictureId, CancellationToken cancellationToken) =>
        db.Pictures
            .Where(p => p.Id == pictureId)
            .Select(p => p.ImageData)
            .SingleOrDefaultAsync(cancellationToken);
}
