namespace BadCousins.Application.Booking;

public interface IBookingRepository
{
    Task<IReadOnlyList<BookingPhotographer>> ListPhotographersExceptAsync(
        int photographerId, CancellationToken cancellationToken);

    /// <summary>
    /// Saves a new customer and their schedule together. Returns false, saving neither, when the
    /// booking overlaps another one, including one being saved at the same moment.
    /// </summary>
    Task<bool> TryAddAsync(NewBooking booking, CancellationToken cancellationToken);
}
