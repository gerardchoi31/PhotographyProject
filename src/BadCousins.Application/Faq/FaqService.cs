using BadCousins.Application.Booking;
using BadCousins.Application.Gallery;
using Microsoft.Extensions.Options;

namespace BadCousins.Application.Faq;

internal sealed class FaqService(
    IFaqRepository faq,
    IOptions<GalleryOptions> galleryOptions,
    IOptions<BookingOptions> bookingOptions) : IFaqService
{
    /// <summary>The event type stored for any event that has none of its own.</summary>
    private const string OtherEventType = "Other";

    public async Task<FaqAnswers> GetAnswersAsync(CancellationToken cancellationToken)
    {
        var photographers = await faq.ListPhotographersExceptAsync(
            galleryOptions.Value.ExcludedPhotographerId, cancellationToken);

        // IDs are given in the order event types are added, whichever photographer they belong to.
        var eventTypes = ListOnce(photographers
            .SelectMany(photographer => photographer.EventTypes)
            .OrderBy(eventType => eventType.Id)
            .Select(eventType => eventType.Name));

        return new FaqAnswers(
            eventTypes.Where(eventType => !IsOther(eventType)).ToList(),
            eventTypes.FirstOrDefault(IsOther),
            ListPrices(eventTypes.OrderBy(IsOther).ToList(), photographers),
            bookingOptions.Value.ReservationFee,
            photographers.Select(photographer => photographer.Name).ToList(),
            ListOnce(photographers.Select(photographer => photographer.Location)));
    }

    private static IReadOnlyList<FaqPriceRow> ListPrices(
        IReadOnlyList<string> eventTypes, IReadOnlyList<FaqPhotographer> photographers)
    {
        var rows = eventTypes
            .Select(eventType => new FaqPriceRow(
                eventType, photographers.Select(photographer => FindOffer(photographer, eventType)).ToList()))
            .ToList();

        return rows.Any(row => row.Offers.Any(offer => offer?.Price is not null)) ? rows : [];
    }

    private static BookingEventType? FindOffer(FaqPhotographer photographer, string eventType) =>
        photographer.EventTypes.FirstOrDefault(offered => IsSame(OptionalText.Clean(offered.Name), eventType));

    private static IReadOnlyList<string> ListOnce(IEnumerable<string?> values) =>
        values
            .Select(OptionalText.Clean)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static bool IsOther(string eventType) => IsSame(eventType, OtherEventType);

    private static bool IsSame(string? first, string second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}
