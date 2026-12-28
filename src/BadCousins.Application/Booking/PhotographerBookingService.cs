namespace BadCousins.Application.Booking;

internal sealed class PhotographerBookingService(IPhotographerBookingRepository bookings, TimeProvider timeProvider)
    : IPhotographerBookingService
{
    private DateTime Now => timeProvider.GetLocalNow().DateTime;

    private DateOnly Today => DateOnly.FromDateTime(Now);

    public Task<IReadOnlyList<PhotographerBooking>> GetUpcomingAsync(
        int photographerId, CancellationToken cancellationToken) =>
        bookings.ListFromAsync(photographerId, Today, cancellationToken);

    public Task<IReadOnlyList<PhotographerBooking>> GetPastAsync(
        int photographerId, CancellationToken cancellationToken) =>
        bookings.ListBeforeAsync(photographerId, Today, cancellationToken);

    public Task<IReadOnlyList<PhotographerBooking>> GetCancelledAsync(
        int photographerId, CancellationToken cancellationToken) =>
        bookings.ListCancelledAsync(photographerId, cancellationToken);

    public Task<PhotographerBooking?> FindAsync(
        int photographerId, int bookingId, CancellationToken cancellationToken) =>
        bookings.FindAsync(photographerId, bookingId, cancellationToken);

    public bool CanCancel(PhotographerBooking booking) =>
        booking.CancelledAt is null && booking.Date.ToDateTime(booking.From) > Now;

    public async Task<bool> CancelAsync(int photographerId, int bookingId, CancellationToken cancellationToken)
    {
        var booking = await FindAsync(photographerId, bookingId, cancellationToken);
        if (booking is null)
        {
            return false;
        }

        if (CanCancel(booking))
        {
            await bookings.CancelAsync(photographerId, bookingId, Now, cancellationToken);
        }

        return true;
    }

    public bool CanApprove(PhotographerBooking booking) =>
        booking.ApprovedAt is null && CanCancel(booking);

    public async Task<bool> ApproveAsync(int photographerId, int bookingId, CancellationToken cancellationToken)
    {
        var booking = await FindAsync(photographerId, bookingId, cancellationToken);
        if (booking is null)
        {
            return false;
        }

        if (CanApprove(booking))
        {
            await bookings.ApproveAsync(photographerId, bookingId, Now, cancellationToken);
        }

        return true;
    }
}
