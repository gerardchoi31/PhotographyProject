namespace BadCousins.Application.Booking;

public interface IPaymentCodeRepository
{
    /// <summary>Lists only this photographer's codes with their images, oldest first.</summary>
    Task<IReadOnlyList<PaymentCode>> ListAsync(int photographerId, CancellationToken cancellationToken);
}
