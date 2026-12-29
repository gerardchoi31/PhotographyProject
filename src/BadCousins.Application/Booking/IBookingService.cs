namespace BadCousins.Application.Booking;

public interface IBookingService
{
    /// <summary>Lists the photographers a visitor can book.</summary>
    Task<IReadOnlyList<BookingPhotographer>> GetPhotographersAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Lists the event types a visitor can choose for this photographer, in the order they were added.
    /// Empty when the photographer has none or cannot be booked.
    /// </summary>
    Task<IReadOnlyList<BookingEventType>> GetEventTypesAsync(int photographerId, CancellationToken cancellationToken);

    /// <summary>Saves the booking and returns no errors, or saves nothing and returns what to correct.</summary>
    Task<IReadOnlyList<BookingError>> BookAsync(BookingRequest request, CancellationToken cancellationToken);
}
