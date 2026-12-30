using BadCousins.Application.Booking;
using BadCousins.Application.Faq;

namespace BadCousins.Web.Tests.Fakes;

internal sealed class FakeFaqRepository : IFaqRepository
{
    /// <summary>Replaces the usual fake photographers.</summary>
    public IReadOnlyList<FaqPhotographer>? Photographers { get; set; }

    public Task<IReadOnlyList<FaqPhotographer>> ListPhotographersExceptAsync(
        int photographerId, CancellationToken cancellationToken) =>
        Task.FromResult(Photographers ?? FakePhotographer.All
            .Where(photographer => photographer.Id != photographerId)
            .Select(photographer => new FaqPhotographer(photographer.Name, "Example City", ListEventTypes(photographer)))
            .ToList());

    private static IReadOnlyList<BookingEventType> ListEventTypes(FakePhotographer photographer) =>
        FakeEventType.All
            .Where(eventType => eventType.Photographer == photographer)
            .Select(eventType => new BookingEventType(eventType.Id, eventType.Name, eventType.Price, eventType.Hours))
            .ToList();
}
