namespace BadCousins.Application.Booking;

internal sealed class BookingService(
    BookingCatalog catalog,
    BookingRequestChecker checker,
    IBookingRepository bookings,
    IPhotographerContactRepository contacts,
    NewBookingNotifier notifier) : IBookingService
{
    public Task<IReadOnlyList<BookingPhotographer>> GetPhotographersAsync(CancellationToken cancellationToken) =>
        catalog.ListPhotographersAsync(cancellationToken);

    public Task<IReadOnlyList<BookingEventType>> GetEventTypesAsync(
        int photographerId, CancellationToken cancellationToken) =>
        catalog.ListEventTypesAsync(photographerId, cancellationToken);

    public async Task<BookingResult> BookAsync(
        BookingRequest request, CancellationToken cancellationToken)
    {
        var check = await checker.CheckAsync(request, cancellationToken);
        if (check.Booking is not { } booking)
        {
            return new(null, check.Errors, IsCustomerEmailed: false);
        }

        // Read before saving, so a failure here cannot look like a booking that was not saved.
        var photographer = await contacts.GetPhotographerAsync(booking.PhotographerId, cancellationToken);

        // From here a browser that disconnects must not stop the emails about a booking that is saved.
        if (!await bookings.TryAddAsync(booking, CancellationToken.None))
        {
            return new(
                null,
                [new(nameof(BookingRequest.From),
                    "This photographer is already booked during that time. Please choose another time or date.")],
                IsCustomerEmailed: false);
        }

        return new(booking, [], await notifier.NotifyAsync(booking, photographer));
    }
}
