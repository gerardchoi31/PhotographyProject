using BadCousins.Application.Booking;

namespace BadCousins.Web.Tests.Fakes;

/// <summary>Holds one booking tomorrow for each of two photographers.</summary>
internal sealed class FakePhotographerBookingRepository : IPhotographerBookingRepository
{
    public const int SecondPhotographersBookingId = 10;
    public const int ThirdPhotographersBookingId = 11;

    private readonly Dictionary<int, (int PhotographerId, PhotographerBooking Booking)> _saved = new()
    {
        [SecondPhotographersBookingId] = (
            FakePhotographer.Second.Id,
            CreateBooking(SecondPhotographersBookingId, "Visitor Two", "visitor-two@example.com")),
        [ThirdPhotographersBookingId] = (
            FakePhotographer.Third.Id,
            CreateBooking(ThirdPhotographersBookingId, "Visitor Three", "visitor-three@example.com"))
    };

    public PhotographerBooking this[int bookingId] => _saved[bookingId].Booking;

    public Task<IReadOnlyList<PhotographerBooking>> ListFromAsync(
        int photographerId, DateOnly date, CancellationToken cancellationToken) =>
        ListAsync(photographerId, booking => booking.CancelledAt is null && booking.Date >= date);

    public Task<IReadOnlyList<PhotographerBooking>> ListBeforeAsync(
        int photographerId, DateOnly date, CancellationToken cancellationToken) =>
        ListAsync(photographerId, booking => booking.CancelledAt is null && booking.Date < date);

    public Task<IReadOnlyList<PhotographerBooking>> ListCancelledAsync(
        int photographerId, CancellationToken cancellationToken) =>
        ListAsync(photographerId, booking => booking.CancelledAt is not null);

    public Task<PhotographerBooking?> FindAsync(
        int photographerId, int bookingId, CancellationToken cancellationToken) =>
        Task.FromResult(Find(photographerId, bookingId));

    public Task<PhotographerContact> GetPhotographerAsync(int photographerId, CancellationToken cancellationToken)
    {
        var photographer = FakePhotographer.All.Single(p => p.Id == photographerId);
        return Task.FromResult(new PhotographerContact(photographer.Name, photographer.Email, null));
    }

    public Task<bool> CancelAsync(
        int photographerId, int bookingId, DateTime cancelledAt, CancellationToken cancellationToken) =>
        ChangeAsync(photographerId, bookingId, booking => booking with { CancelledAt = cancelledAt });

    public Task<bool> ApproveAsync(
        int photographerId, int bookingId, DateTime approvedAt, CancellationToken cancellationToken) =>
        ChangeAsync(photographerId, bookingId, booking => booking with { ApprovedAt = approvedAt });

    private Task<bool> ChangeAsync(
        int photographerId, int bookingId, Func<PhotographerBooking, PhotographerBooking> change)
    {
        if (Find(photographerId, bookingId) is not { } booking)
        {
            return Task.FromResult(false);
        }

        _saved[bookingId] = (photographerId, change(booking));
        return Task.FromResult(true);
    }

    private PhotographerBooking? Find(int photographerId, int bookingId) =>
        _saved.TryGetValue(bookingId, out var saved) && saved.PhotographerId == photographerId ? saved.Booking : null;

    private Task<IReadOnlyList<PhotographerBooking>> ListAsync(
        int photographerId, Func<PhotographerBooking, bool> isListed) =>
        Task.FromResult<IReadOnlyList<PhotographerBooking>>(
            _saved.Values
                .Where(saved => saved.PhotographerId == photographerId && isListed(saved.Booking))
                .Select(saved => saved.Booking)
                .ToList());

    private static PhotographerBooking CreateBooking(int id, string customerName, string customerEmail) => new(
        id,
        FakeTimeProvider.Today.AddDays(1),
        new TimeOnly(10, 0),
        new TimeOnly(12, 0),
        customerName,
        customerEmail,
        null,
        null,
        null);
}
