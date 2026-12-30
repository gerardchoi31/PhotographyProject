using System.Data;
using BadCousins.Application.Booking;
using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BadCousins.Infrastructure.Persistence;

internal sealed class BookingRepository(PhotographyDbContext db) : IBookingRepository
{
    public async Task<IReadOnlyList<BookingPhotographer>> ListPhotographersExceptAsync(
        int photographerId, CancellationToken cancellationToken) =>
        await db.Photographers
            .Where(p => p.Id != photographerId)
            .OrderBy(p => p.Id)
            .Select(p => new BookingPhotographer(p.Id, p.FirstName + " " + p.LastName))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BookingEventType>> ListEventTypesAsync(
        int photographerId, CancellationToken cancellationToken) =>
        await db.EventTypes
            .Where(e => e.PhotographerId == photographerId)
            .OrderBy(e => e.Id)
            .Select(e => new BookingEventType(e.Id, e.Name, e.Rate == null ? null : e.Rate.Price, e.Hours))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TakenTime>> ListTakenTimesAsync(
        int photographerId, DateOnly firstDate, DateOnly lastDate, CancellationToken cancellationToken) =>
        await db.Schedules
            .TakingUpTimeOf(photographerId)
            .Where(s => s.Date >= firstDate && s.Date <= lastDate)
            .OrderBy(s => s.Date)
            .ThenBy(s => s.StartTime)
            .Select(s => new TakenTime(s.Date, s.StartTime, s.EndTime))
            .ToListAsync(cancellationToken);

    public Task<bool> TryAddAsync(NewBooking booking, CancellationToken cancellationToken)
    {
        Schedule? added = null;

        // Serializable stops two visitors both finding the slot free: SQL Server makes one of them
        // the deadlock victim, and the retry then finds the other's booking.
        return db.Database.CreateExecutionStrategy().ExecuteInTransactionAsync(
            async token =>
            {
                // A retry starts again from nothing, so it cannot save what a failed attempt left behind.
                db.ChangeTracker.Clear();
                added = null;

                if (await db.Schedules.OverlappingWith(booking).AnyAsync(token))
                {
                    return false;
                }

                var schedule = CreateSchedule(booking);
                db.Schedules.Add(schedule);
                await db.SaveChangesAsync(token);
                added = schedule;
                return true;
            },
            // Asked when the connection fails during the commit, to avoid booking twice.
            async token => added is not null && await db.Schedules.AnyAsync(s => s.Id == added.Id, token),
            IsolationLevel.Serializable,
            cancellationToken);
    }

    private static Schedule CreateSchedule(NewBooking booking) => new()
    {
        PhotographerId = booking.PhotographerId,
        Date = booking.Date,
        StartTime = booking.From,
        EndTime = booking.To,
        Price = booking.Price,
        Customer = new Customer
        {
            PhotographerId = booking.PhotographerId,
            FirstName = booking.FirstName,
            LastName = booking.LastName,
            Email = booking.Email,
            Phone = booking.Phone,
            EventType = booking.EventType
        }
    };
}
