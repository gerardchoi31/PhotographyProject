using System.Linq.Expressions;
using BadCousins.Application.Booking;
using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Persistence;

internal sealed class PhotographerBookingRepository(PhotographyDbContext db) : IPhotographerBookingRepository
{
    private static readonly Expression<Func<Schedule, PhotographerBooking>> _toBooking =
        s => new PhotographerBooking(
            s.Id,
            s.Date,
            s.StartTime,
            s.EndTime,
            s.Customer!.FirstName + " " + s.Customer.LastName,
            s.Customer.Email,
            s.Customer.Phone,
            s.CancelledAt,
            s.ApprovedAt);

    public async Task<IReadOnlyList<PhotographerBooking>> ListFromAsync(
        int photographerId, DateOnly date, CancellationToken cancellationToken) =>
        await db.Schedules
            .Where(s => s.PhotographerId == photographerId && s.CancelledAt == null && s.Date >= date)
            .OrderBy(s => s.Date)
            .ThenBy(s => s.StartTime)
            .ThenBy(s => s.Id)
            .Select(_toBooking)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PhotographerBooking>> ListBeforeAsync(
        int photographerId, DateOnly date, CancellationToken cancellationToken) =>
        await db.Schedules
            .Where(s => s.PhotographerId == photographerId && s.CancelledAt == null && s.Date < date)
            .OrderByDescending(s => s.Date)
            .ThenByDescending(s => s.StartTime)
            .ThenByDescending(s => s.Id)
            .Select(_toBooking)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PhotographerBooking>> ListCancelledAsync(
        int photographerId, CancellationToken cancellationToken) =>
        await db.Schedules
            .Where(s => s.PhotographerId == photographerId && s.CancelledAt != null)
            .OrderByDescending(s => s.CancelledAt)
            .ThenByDescending(s => s.Id)
            .Select(_toBooking)
            .ToListAsync(cancellationToken);

    public Task<PhotographerBooking?> FindAsync(
        int photographerId, int bookingId, CancellationToken cancellationToken) =>
        db.Schedules
            .Where(s => s.Id == bookingId && s.PhotographerId == photographerId)
            .Select(_toBooking)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<PhotographerContact> GetPhotographerAsync(int photographerId, CancellationToken cancellationToken) =>
        db.Photographers
            .Where(p => p.Id == photographerId)
            .Select(p => new PhotographerContact(p.FirstName + " " + p.LastName, p.Email, p.Phone))
            .SingleAsync(cancellationToken);

    public async Task<bool> CancelAsync(
        int photographerId, int bookingId, DateTime cancelledAt, CancellationToken cancellationToken) =>
        await db.Schedules
            .Where(s => s.Id == bookingId && s.PhotographerId == photographerId && s.CancelledAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(s => s.CancelledAt, cancelledAt), cancellationToken) > 0;

    public async Task<bool> ApproveAsync(
        int photographerId, int bookingId, DateTime approvedAt, CancellationToken cancellationToken) =>
        await db.Schedules
            .Where(s => s.Id == bookingId && s.PhotographerId == photographerId
                && s.CancelledAt == null && s.ApprovedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(s => s.ApprovedAt, approvedAt), cancellationToken) > 0;
}
