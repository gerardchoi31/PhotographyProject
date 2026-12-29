using BadCousins.Application.Booking;

namespace BadCousins.Web.Tests.Fakes;

internal sealed class FakeBookingRepository : IBookingRepository
{
    public List<NewBooking> Saved { get; } = [];

    public Task<IReadOnlyList<BookingPhotographer>> ListPhotographersExceptAsync(
        int photographerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<BookingPhotographer>>(
            FakePhotographer.All
                .Where(photographer => photographer.Id != photographerId)
                .Select(photographer => new BookingPhotographer(photographer.Id, photographer.Name))
                .ToList());

    public Task<IReadOnlyList<TakenTime>> ListTakenTimesAsync(
        int photographerId, DateOnly firstDate, DateOnly lastDate, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TakenTime>>([]);

    public Task<bool> TryAddAsync(NewBooking booking, CancellationToken cancellationToken)
    {
        Saved.Add(booking);
        return Task.FromResult(true);
    }
}
