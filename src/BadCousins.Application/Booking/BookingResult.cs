namespace BadCousins.Application.Booking;

/// <summary>
/// <paramref name="Booking"/> is what was saved, or null when there are errors. <paramref name="IsCustomerEmailed"/> says whether the mail
/// server accepted the customer's email, which does not mean that it arrived.
/// </summary>
public sealed record BookingResult(NewBooking? Booking, IReadOnlyList<BookingError> Errors, bool IsCustomerEmailed);
