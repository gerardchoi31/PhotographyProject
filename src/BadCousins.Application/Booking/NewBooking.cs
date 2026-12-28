namespace BadCousins.Application.Booking;

/// <summary>A checked booking, ready to save.</summary>
public sealed record NewBooking(
    DateOnly Date,
    TimeOnly From,
    TimeOnly To,
    int PhotographerId,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? EventType);
