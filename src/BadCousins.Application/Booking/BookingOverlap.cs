using System.Linq.Expressions;
using BadCousins.Domain.Entities;

namespace BadCousins.Application.Booking;

/// <summary>An expression, so the database query and the unit tests use the same rule.</summary>
public static class BookingOverlap
{
    /// <summary>
    /// Matches the photographer's schedules that share time with the booking.
    /// One that ends when the other starts does not overlap.
    /// </summary>
    public static Expression<Func<Schedule, bool>> With(NewBooking booking) =>
        schedule => schedule.PhotographerId == booking.PhotographerId
            && schedule.Date == booking.Date
            && schedule.StartTime < booking.To
            && schedule.EndTime > booking.From;
}
