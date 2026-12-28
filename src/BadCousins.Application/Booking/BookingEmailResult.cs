namespace BadCousins.Application.Booking;

/// <summary>What happened to the customer's email after a photographer approved or cancelled a booking.</summary>
public enum BookingEmailResult
{
    /// <summary>The booking was left as it was, so there was nothing to tell the customer.</summary>
    NothingChanged,

    /// <summary>The mail server accepted the email, which does not mean that it arrived.</summary>
    Sent,

    NotSent,

    /// <summary>The booking has no email address for the customer.</summary>
    NoAddress
}
