namespace BadCousins.Application.Booking;

/// <summary>Field is the name of the <see cref="BookingRequest"/> property the message is about.</summary>
public sealed record BookingError(string Field, string Message);
