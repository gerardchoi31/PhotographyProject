namespace BadCousins.Application.Booking;

public interface IPhotographerBookingService
{
    /// <summary>
    /// Lists the photographer's own bookings from today onwards, without cancelled ones. Those that can still be
    /// approved come first, then the rest, each earliest first.
    /// </summary>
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
    /// Cancels the photographer's own booking and emails the customer. Returns null when the photographer has no
    /// such booking. One that has started or is already cancelled is left as it is, and nothing is sent.
    /// </summary>
    Task<BookingEmailResult?> CancelAsync(
        int photographerId, int bookingId, CancellationToken cancellationToken);

    /// <summary>Whether the booking is neither approved, cancelled nor started.</summary>
    bool CanApprove(PhotographerBooking booking);

    /// <summary>
    /// Approves the photographer's own booking and emails the customer. Returns null when the photographer has no
    /// such booking. One that has started, is cancelled or is already approved is left as it is, and nothing is sent.
    /// </summary>
    Task<BookingEmailResult?> ApproveAsync(
        int photographerId, int bookingId, CancellationToken cancellationToken);
}
