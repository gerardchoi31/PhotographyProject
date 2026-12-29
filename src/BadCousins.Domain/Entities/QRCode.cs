namespace BadCousins.Domain.Entities;

public sealed class QRCode
{
    public int Id { get; init; }
    public int PhotographerId { get; init; }
    public required string PaymentType { get; init; }
    public required string AccountName { get; init; }
    public required byte[] ImageData { get; init; }
}
