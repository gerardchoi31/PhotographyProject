namespace BadCousins.Application.Booking;

public sealed class BookingOptions
{
    public const string SectionName = "Booking";

    /// <summary>What a customer pays to reserve any booking, in pesos.</summary>
    public decimal ReservationFee { get; set; }
}
