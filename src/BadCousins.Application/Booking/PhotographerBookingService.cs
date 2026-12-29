using BadCousins.Application.Emails;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Booking;

internal sealed class PhotographerBookingService(
    IPhotographerBookingRepository bookings,
    IPhotographerContactRepository contacts,
    IPaymentCodeRepository paymentCodes,
    IEmailSender emails,
    IOptions<BookingOptions> options,
    TimeProvider timeProvider) : IPhotographerBookingService
{
    private DateTime Now => timeProvider.GetLocalNow().DateTime;

    private DateOnly Today => DateOnly.FromDateTime(Now);

    public async Task<IReadOnlyList<PhotographerBooking>> GetUpcomingAsync(
        int photographerId, CancellationToken cancellationToken)
    {
        var upcoming = await bookings.ListFromAsync(photographerId, Today, cancellationToken);

        return [.. upcoming
            .OrderByDescending(CanApprove)
            .ThenBy(booking => booking.Date)
            .ThenBy(booking => booking.From)
            .ThenBy(booking => booking.Id)];
    }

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

    public async Task<BookingEmailResult?> CancelAsync(
        int photographerId, int bookingId, CancellationToken cancellationToken)
    {
        var booking = await FindAsync(photographerId, bookingId, cancellationToken);
        if (booking is null)
        {
            return null;
        }

        if (!CanCancel(booking))
        {
            return BookingEmailResult.NothingChanged;
        }

        var photographer = await contacts.GetPhotographerAsync(photographerId, cancellationToken);

        // From here a browser that disconnects must not stop the email about a booking that has changed.
        return await bookings.CancelAsync(photographerId, bookingId, Now, CancellationToken.None)
            ? await SendAsync(booking.CustomerEmail, to => BookingEmail.CreateCancellation(to, booking, photographer))
            : BookingEmailResult.NothingChanged;
    }

    public bool CanApprove(PhotographerBooking booking) =>
        booking.ApprovedAt is null && CanCancel(booking);

    public async Task<BookingEmailResult?> ApproveAsync(
        int photographerId, int bookingId, CancellationToken cancellationToken)
    {
        var booking = await FindAsync(photographerId, bookingId, cancellationToken);
        if (booking is null)
        {
            return null;
        }

        if (!CanApprove(booking))
        {
            return BookingEmailResult.NothingChanged;
        }

        var photographer = await contacts.GetPhotographerAsync(photographerId, cancellationToken);

        var codes = await paymentCodes.ListAsync(photographerId, cancellationToken);

        // From here a browser that disconnects must not stop the email about a booking that has changed.
        return await bookings.ApproveAsync(photographerId, bookingId, Now, CancellationToken.None)
            ? await SendAsync(booking.CustomerEmail, to => BookingEmail.CreateApproval(
                to, booking, photographer, options.Value.ReservationFee, codes))
            : BookingEmailResult.NothingChanged;
    }

    private async Task<BookingEmailResult> SendAsync(string? address, Func<string, EmailMessage> createEmail)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return BookingEmailResult.NoAddress;
        }

        return EmailAddress.IsValid(address) && await emails.SendAsync(createEmail(address), CancellationToken.None)
            ? BookingEmailResult.Sent
            : BookingEmailResult.NotSent;
    }
}
