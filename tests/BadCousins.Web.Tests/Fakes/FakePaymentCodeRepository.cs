using BadCousins.Application.Booking;

namespace BadCousins.Web.Tests.Fakes;

internal sealed class FakePaymentCodeRepository : IPaymentCodeRepository
{
    public Task<IReadOnlyList<PaymentCode>> ListAsync(int photographerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PaymentCode>>(
            [new("Example Pay", $"Account {photographerId}", [0xFF, 0xD8, 0xFF, 0xE0])]);
}
