namespace BadCousins.Application.Booking;

/// <summary>When a photographer is busy. It says nothing else about the booking, because every visitor can see it.</summary>
public sealed record TakenTime(DateOnly Date, TimeOnly From, TimeOnly To);
