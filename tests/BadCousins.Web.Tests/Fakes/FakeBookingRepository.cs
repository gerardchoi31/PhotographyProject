using BadCousins.Application.Booking;

namespace BadCousins.Web.Tests.Fakes;

internal sealed class FakeBookingRepository : IBookingRepository
{
    public List<NewBooking> Saved { get; } = [];

    public List<(int PhotographerId, TakenTime Time)> TakenTimes { get; } = [];

    public Task<IReadOnlyList<BookingPhotographer>> ListPhotographersExceptAsync(
        int photographerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<BookingPhotographer>>(
            FakePhotographer.All
                .Where(photographer => photographer.Id != photographerId)
                .Select(photographer => new BookingPhotographer(photographer.Id, photographer.Name))
                .ToList());

    public Task<IReadOnlyList<BookingEventType>> ListEventTypesAsync(
        int photographerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<BookingEventType>>(
            FakeEventType.All
                .Where(eventType => eventType.Photographer.Id == photographerId)
                .Select(eventType => new BookingEventType(eventType.Id, eventType.Name, eventType.Price, eventType.Hours))
                .ToList());

    public Task<IReadOnlyList<TakenTime>> ListTakenTimesAsync(
        int photographerId, DateOnly firstDate, DateOnly lastDate, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TakenTime>>(
            TakenTimes
                .Where(taken => taken.PhotographerId == photographerId
                    && taken.Time.Date >= firstDate && taken.Time.Date <= lastDate)
                .Select(taken => taken.Time)
                .OrderBy(time => time.Date)
                .ThenBy(time => time.From)
                .ToList());

    public Task<bool> TryAddAsync(NewBooking booking, CancellationToken cancellationToken)
    {
        Saved.Add(booking);
        return Task.FromResult(true);
    }
}
