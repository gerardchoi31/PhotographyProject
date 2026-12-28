namespace BadCousins.Application.Booking;

public interface IBookingService
{
    /// <summary>Lists the photographers a visitor can book.</summary>
    Task<IReadOnlyList<BookingPhotographer>> GetPhotographersAsync(CancellationToken cancellationToken);

    /// <summary>Saves the booking and returns no errors, or saves nothing and returns what to correct.</summary>
    Task<IReadOnlyList<BookingError>> BookAsync(BookingRequest request, CancellationToken cancellationToken);
}
