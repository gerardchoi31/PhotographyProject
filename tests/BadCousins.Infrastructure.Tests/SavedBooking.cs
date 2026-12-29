namespace BadCousins.Infrastructure.Tests;

/// <summary>A schedule and its customer as stored.</summary>
internal sealed record SavedBooking(
    int PhotographerId,
    int CustomerPhotographerId,
    DateOnly Date,
    TimeOnly From,
    TimeOnly To,
    string FirstName,
    string LastName,
    string? Email,
    string? Phone,
    string? EventType,
    DateTime? CancelledAt,
    DateTime? ApprovedAt,
    decimal? Price);
