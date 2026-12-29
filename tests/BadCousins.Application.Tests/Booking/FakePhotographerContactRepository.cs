using BadCousins.Application.Booking;

namespace BadCousins.Application.Tests.Booking;

/// <summary>Gives the same contact details whichever photographer is asked for.</summary>
internal sealed class FakePhotographerContactRepository : IPhotographerContactRepository
{
    public PhotographerContact Photographer { get; set; } =
        new("Test Photographer", "photographer@example.com", "555 0100");

    public Task<PhotographerContact> GetPhotographerAsync(int photographerId, CancellationToken cancellationToken) =>
        Task.FromResult(Photographer);
}
