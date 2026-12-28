namespace BadCousins.Application.Booking;

/// <summary>What the visitor entered, not yet checked. The maximum lengths match the Customers columns.</summary>
public sealed record BookingRequest(
    DateOnly? Date,
    TimeOnly? From,
    TimeOnly? To,
    int? PhotographerId,
    string? FirstName,
    string? LastName,
    string? Email,
    string? Phone,
    string? EventType)
{
    public const int NameMaxLength = 50;
    public const int EmailMaxLength = 255;
    public const int PhoneMaxLength = 20;
    public const int EventTypeMaxLength = 100;
}
