namespace BadCousins.Application.Booking;

/// <summary>A QR code that pays a photographer, with the payment service and the name on the account.</summary>
public sealed record PaymentCode(string PaymentType, string AccountName, byte[] Image);
