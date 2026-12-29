namespace BadCousins.Application.Booking;

/// <summary>
/// The booking is saved when there are no errors. <paramref name="IsCustomerEmailed"/> says whether the mail
/// server accepted the customer's email, which does not mean that it arrived.
/// </summary>
public sealed record BookingResult(IReadOnlyList<BookingError> Errors, bool IsCustomerEmailed);
