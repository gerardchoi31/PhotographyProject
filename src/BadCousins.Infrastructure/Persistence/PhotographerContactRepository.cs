using BadCousins.Application.Booking;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Persistence;

internal sealed class PhotographerContactRepository(PhotographyDbContext db) : IPhotographerContactRepository
{
    public Task<PhotographerContact> GetPhotographerAsync(int photographerId, CancellationToken cancellationToken) =>
        db.Photographers
            .Where(p => p.Id == photographerId)
            .Select(p => new PhotographerContact(p.FirstName + " " + p.LastName, p.Email, p.Phone))
            .SingleAsync(cancellationToken);
}
