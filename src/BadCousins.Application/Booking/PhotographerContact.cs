namespace BadCousins.Application.Booking;

/// <summary>How a customer can reach their photographer.</summary>
public sealed record PhotographerContact(string Name, string Email, string? Phone);
