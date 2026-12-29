using BadCousins.Application.Booking;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Persistence;

internal sealed class PaymentCodeRepository(PhotographyDbContext db) : IPaymentCodeRepository
{
    public async Task<IReadOnlyList<PaymentCode>> ListAsync(int photographerId, CancellationToken cancellationToken) =>
        await db.QRCodes
            .Where(q => q.PhotographerId == photographerId)
            .OrderBy(q => q.Id)
            .Select(q => new PaymentCode(q.PaymentType, q.AccountName, q.ImageData))
            .ToListAsync(cancellationToken);
}
