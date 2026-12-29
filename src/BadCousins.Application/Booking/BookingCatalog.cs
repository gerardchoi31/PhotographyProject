using BadCousins.Application.Gallery;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Booking;

/// <summary>What a visitor can choose from when booking, without the excluded photographer and their event types.</summary>
internal sealed class BookingCatalog(IBookingRepository bookings, IOptions<GalleryOptions> options)
{
    public Task<IReadOnlyList<BookingPhotographer>> ListPhotographersAsync(CancellationToken cancellationToken) =>
        bookings.ListPhotographersExceptAsync(options.Value.ExcludedPhotographerId, cancellationToken);

    public async Task<IReadOnlyList<BookingEventType>> ListEventTypesAsync(
        int photographerId, CancellationToken cancellationToken) =>
        photographerId == options.Value.ExcludedPhotographerId
            ? []
            : await bookings.ListEventTypesAsync(photographerId, cancellationToken);
}
