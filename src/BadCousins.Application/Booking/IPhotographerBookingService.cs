namespace BadCousins.Application.Booking;

public interface IPhotographerBookingService
{
    /// <summary>Lists the photographer's own bookings from today onwards, earliest first, without cancelled ones.</summary>
    Task<IReadOnlyList<PhotographerBooking>> GetUpcomingAsync(int photographerId, CancellationToken cancellationToken);

    /// <summary>Lists the photographer's own bookings before today, latest first, without cancelled ones.</summary>
    Task<IReadOnlyList<PhotographerBooking>> GetPastAsync(int photographerId, CancellationToken cancellationToken);

    /// <summary>Lists the photographer's own cancelled bookings of any date, last cancelled first.</summary>
    Task<IReadOnlyList<PhotographerBooking>> GetCancelledAsync(int photographerId, CancellationToken cancellationToken);

    /// <summary>Returns null when the photographer has no such booking, even if another one does.</summary>
    Task<PhotographerBooking?> FindAsync(int photographerId, int bookingId, CancellationToken cancellationToken);

    /// <summary>Whether the booking is neither cancelled nor started.</summary>
    bool CanCancel(PhotographerBooking booking);

    /// <summary>
    /// Cancels the photographer's own booking. Returns false when they have no such booking.
    /// One that has started or is already cancelled is left as it is.
    /// </summary>
    Task<bool> CancelAsync(int photographerId, int bookingId, CancellationToken cancellationToken);

    /// <summary>Whether the booking is neither approved, cancelled nor started.</summary>
    bool CanApprove(PhotographerBooking booking);

    /// <summary>
    /// Approves the photographer's own booking. Returns false when they have no such booking.
    /// One that has started, is cancelled or is already approved is left as it is.
    /// </summary>
    Task<bool> ApproveAsync(int photographerId, int bookingId, CancellationToken cancellationToken);
}
