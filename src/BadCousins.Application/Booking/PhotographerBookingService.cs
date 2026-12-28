namespace BadCousins.Application.Booking;

internal sealed class PhotographerBookingService(IPhotographerBookingRepository bookings, TimeProvider timeProvider)
    : IPhotographerBookingService
{
    private DateOnly Today => DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

    public Task<IReadOnlyList<PhotographerBooking>> GetUpcomingAsync(
        int photographerId, CancellationToken cancellationToken) =>
        bookings.ListFromAsync(photographerId, Today, cancellationToken);

    public Task<IReadOnlyList<PhotographerBooking>> GetPastAsync(
        int photographerId, CancellationToken cancellationToken) =>
        bookings.ListBeforeAsync(photographerId, Today, cancellationToken);
}
