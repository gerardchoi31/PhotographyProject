namespace BadCousins.Application.Booking;

public interface IPhotographerBookingService
{
    /// <summary>Lists the photographer's own bookings from today onwards, earliest first.</summary>
    Task<IReadOnlyList<PhotographerBooking>> GetUpcomingAsync(int photographerId, CancellationToken cancellationToken);

    /// <summary>Lists the photographer's own bookings before today, latest first.</summary>
    Task<IReadOnlyList<PhotographerBooking>> GetPastAsync(int photographerId, CancellationToken cancellationToken);
}
