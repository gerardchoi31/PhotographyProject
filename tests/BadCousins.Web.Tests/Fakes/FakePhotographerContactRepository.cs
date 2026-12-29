using BadCousins.Application.Booking;

namespace BadCousins.Web.Tests.Fakes;

internal sealed class FakePhotographerContactRepository : IPhotographerContactRepository
{
    public Task<PhotographerContact> GetPhotographerAsync(int photographerId, CancellationToken cancellationToken)
    {
        var photographer = FakePhotographer.All.Single(p => p.Id == photographerId);
        return Task.FromResult(new PhotographerContact(photographer.Name, photographer.Email, null));
    }
}
