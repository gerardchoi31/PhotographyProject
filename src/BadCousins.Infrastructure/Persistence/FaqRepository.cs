using BadCousins.Application.Booking;
using BadCousins.Application.Faq;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Persistence;

internal sealed class FaqRepository(PhotographyDbContext db) : IFaqRepository
{
    public async Task<IReadOnlyList<FaqPhotographer>> ListPhotographersExceptAsync(
        int photographerId, CancellationToken cancellationToken) =>
        await db.Photographers
            .Where(p => p.Id != photographerId)
            .OrderBy(p => p.Id)
            .Select(p => new FaqPhotographer(
                p.FirstName + " " + p.LastName,
                p.Location,
                db.EventTypes
                    .Where(e => e.PhotographerId == p.Id)
                    .OrderBy(e => e.Id)
                    .Select(e => new BookingEventType(e.Id, e.Name, e.Rate == null ? null : e.Rate.Price, e.Hours))
                    .ToList()))
            .ToListAsync(cancellationToken);
}
