using BadCousins.Application.Emails;

namespace BadCousins.Application.Booking;

/// <summary>Emails the photographer and the customer about a booking that has just been saved.</summary>
internal sealed class NewBookingNotifier(IEmailSender emails)
{
    /// <summary>
    /// Returns whether the customer was emailed. Takes no cancellation token, because a browser that disconnects
    /// must not stop the emails about a booking that is saved.
    /// </summary>
    public async Task<bool> NotifyAsync(NewBooking booking, PhotographerContact photographer)
    {
        // Sent together, so a slow mail server keeps the visitor waiting once and not twice.
        var toPhotographer = SendAsync(BookingEmail.CreateNotice(booking, photographer));
        var toCustomer = SendAsync(BookingEmail.CreateReceipt(booking, photographer));
        await Task.WhenAll(toPhotographer, toCustomer);

        return await toCustomer;
    }

    private async Task<bool> SendAsync(EmailMessage email) =>
        EmailAddress.IsValid(email.To) && await emails.SendAsync(email, CancellationToken.None);
}
