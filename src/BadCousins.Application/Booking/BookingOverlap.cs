using BadCousins.Domain.Entities;

namespace BadCousins.Application.Booking;

/// <summary>Filters for queries, so the database and the unit tests use the same rules.</summary>
public static class BookingOverlap
{
    /// <summary>
    /// The photographer's schedules that take up time; a cancelled one does not. The calendar and the check
    /// on saving both start here, so a rule about which schedules count belongs only in this method.
    /// </summary>
    public static IQueryable<Schedule> TakingUpTimeOf(this IQueryable<Schedule> schedules, int photographerId) =>
        schedules.Where(schedule => schedule.PhotographerId == photographerId && schedule.CancelledAt == null);

    /// <summary>
    /// The photographer's schedules that share time with the booking.
    /// One that ends when the other starts does not overlap.
    /// </summary>
    public static IQueryable<Schedule> OverlappingWith(this IQueryable<Schedule> schedules, NewBooking booking) =>
        schedules
            .TakingUpTimeOf(booking.PhotographerId)
            .Where(schedule => schedule.Date == booking.Date
                && schedule.StartTime < booking.To
                && schedule.EndTime > booking.From);
}
