namespace BadCousins.Application.Booking;

public interface IPhotographerBookingRepository
{
    /// <summary>Lists only this photographer's bookings on the date or later, earliest first.</summary>
    Task<IReadOnlyList<PhotographerBooking>> ListFromAsync(
        int photographerId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>Lists only this photographer's bookings before the date, latest first.</summary>
    Task<IReadOnlyList<PhotographerBooking>> ListBeforeAsync(
        int photographerId, DateOnly date, CancellationToken cancellationToken);
}
