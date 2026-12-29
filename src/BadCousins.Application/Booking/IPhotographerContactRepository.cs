namespace BadCousins.Application.Booking;

public interface IPhotographerContactRepository
{
    Task<PhotographerContact> GetPhotographerAsync(int photographerId, CancellationToken cancellationToken);
}
