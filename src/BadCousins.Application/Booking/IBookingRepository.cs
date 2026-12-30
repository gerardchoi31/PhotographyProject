namespace BadCousins.Application.Booking;

public interface IBookingRepository
{
    Task<IReadOnlyList<BookingPhotographer>> ListPhotographersExceptAsync(
        int photographerId, CancellationToken cancellationToken);

    /// <summary>Lists this photographer's event types and their prices, in the order they were added.</summary>
    Task<IReadOnlyList<BookingEventType>> ListEventTypesAsync(int photographerId, CancellationToken cancellationToken);

    /// <summary>Lists when this photographer is booked, from the first date to the last, earliest first.</summary>
    Task<IReadOnlyList<TakenTime>> ListTakenTimesAsync(
        int photographerId, DateOnly firstDate, DateOnly lastDate, CancellationToken cancellationToken);

    /// <summary>
    /// Saves a new customer and their schedule together. Returns false, saving neither, when the
    /// booking overlaps another one or leaves no rest between them, including one being saved at the same moment.
    /// </summary>
    Task<bool> TryAddAsync(NewBooking booking, CancellationToken cancellationToken);
}
