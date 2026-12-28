namespace BadCousins.Application.Booking;

public interface IPhotographerBookingRepository
{
    /// <summary>Lists only this photographer's bookings on the date or later, earliest first, without cancelled ones.</summary>
    Task<IReadOnlyList<PhotographerBooking>> ListFromAsync(
        int photographerId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>Lists only this photographer's bookings before the date, latest first, without cancelled ones.</summary>
    Task<IReadOnlyList<PhotographerBooking>> ListBeforeAsync(
        int photographerId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>Lists only this photographer's cancelled bookings of any date, last cancelled first.</summary>
    Task<IReadOnlyList<PhotographerBooking>> ListCancelledAsync(
        int photographerId, CancellationToken cancellationToken);

    /// <summary>Returns null when this photographer has no such booking, even if another one does.</summary>
    Task<PhotographerBooking?> FindAsync(int photographerId, int bookingId, CancellationToken cancellationToken);

    Task<PhotographerContact> GetPhotographerAsync(int photographerId, CancellationToken cancellationToken);

    /// <summary>
    /// Marks this photographer's booking as cancelled in a single update. One that is already cancelled
    /// keeps its first time, including when both are cancelled at the same moment. Returns whether this call
    /// changed the booking.
    /// </summary>
    Task<bool> CancelAsync(int photographerId, int bookingId, DateTime cancelledAt, CancellationToken cancellationToken);

    /// <summary>
    /// Marks this photographer's booking as approved in a single update, unless it is cancelled. One that is
    /// already approved keeps its first time, including when both are approved at the same moment. Returns
    /// whether this call changed the booking.
    /// </summary>
    Task<bool> ApproveAsync(int photographerId, int bookingId, DateTime approvedAt, CancellationToken cancellationToken);
}
