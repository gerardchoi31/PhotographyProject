using BadCousins.Application.Booking;

namespace BadCousins.Application.Tests.Booking;

internal sealed class FakePaymentCodeRepository : IPaymentCodeRepository
{
    public List<(int PhotographerId, PaymentCode Code)> Saved { get; } = [];

    public Task<IReadOnlyList<PaymentCode>> ListAsync(int photographerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PaymentCode>>(
            Saved.Where(saved => saved.PhotographerId == photographerId).Select(saved => saved.Code).ToList());
}
