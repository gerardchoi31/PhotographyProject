namespace BadCousins.Application.Booking;

/// <summary>The booking to save, or null and the errors to correct.</summary>
internal sealed record BookingCheck(NewBooking? Booking, IReadOnlyList<BookingError> Errors);
