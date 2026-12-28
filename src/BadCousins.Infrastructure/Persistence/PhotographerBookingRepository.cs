using System.Linq.Expressions;
using BadCousins.Application.Booking;
using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Persistence;

internal sealed class PhotographerBookingRepository(PhotographyDbContext db) : IPhotographerBookingRepository
{
    private static readonly Expression<Func<Schedule, PhotographerBooking>> _toBooking =
        s => new PhotographerBooking(
            s.Date,
            s.StartTime,
            s.EndTime,
            s.Customer!.FirstName + " " + s.Customer.LastName,
            s.Customer.Email,
            s.Customer.Phone);

    public async Task<IReadOnlyList<PhotographerBooking>> ListFromAsync(
        int photographerId, DateOnly date, CancellationToken cancellationToken) =>
        await db.Schedules
            .Where(s => s.PhotographerId == photographerId && s.Date >= date)
            .OrderBy(s => s.Date)
            .ThenBy(s => s.StartTime)
            .ThenBy(s => s.Id)
            .Select(_toBooking)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PhotographerBooking>> ListBeforeAsync(
        int photographerId, DateOnly date, CancellationToken cancellationToken) =>
        await db.Schedules
            .Where(s => s.PhotographerId == photographerId && s.Date < date)
            .OrderByDescending(s => s.Date)
            .ThenByDescending(s => s.StartTime)
            .ThenByDescending(s => s.Id)
            .Select(_toBooking)
            .ToListAsync(cancellationToken);
}
