using BadCousins.Domain.Entities;

namespace BadCousins.Application.Booking;

/// <summary>
/// When a booking gets in the way of another. The calendar and the check on saving both decide it here, and the
/// filters are for queries, so the database and the unit tests use the same rules.
/// </summary>
public static class BookingOverlap
{
    /// <summary>How long a photographer needs after each booking to rest and travel.</summary>
    private const int RestHours = 1;

    /// <summary>
    /// The photographer's schedules that take up time; a cancelled one does not. The calendar and the check
    /// on saving both start here, so a rule about which schedules count belongs only in this method.
    /// </summary>
    public static IQueryable<Schedule> TakingUpTimeOf(this IQueryable<Schedule> schedules, int photographerId) =>
        schedules.Where(schedule => schedule.PhotographerId == photographerId && schedule.CancelledAt == null);

    /// <summary>
    /// The photographer's schedules that share time with the booking, or leave no rest between the two.
    /// </summary>
    public static IQueryable<Schedule> OverlappingWith(this IQueryable<Schedule> schedules, NewBooking booking)
    {
        var (from, to) = AddRest(booking.From, booking.To);

        return schedules
            .TakingUpTimeOf(booking.PhotographerId)
            .Where(schedule => schedule.Date == booking.Date && schedule.StartTime < to && schedule.EndTime > from);
    }

    /// <summary>The same rule for a time that is already loaded, on the same date.</summary>
    public static bool Overlaps(this TakenTime taken, TimeOnly start, TimeOnly end)
    {
        var (from, to) = AddRest(start, end);

        return taken.From < to && taken.To > from;
    }

    // Added to the offered time, never to a stored one: those can end near midnight, where TimeOnly starts again from
    // zero. Before it is the other booking's rest, and after it is its own.
    private static (TimeOnly From, TimeOnly To) AddRest(TimeOnly from, TimeOnly to) =>
        (from.AddHours(-RestHours), to.AddHours(RestHours));
}
