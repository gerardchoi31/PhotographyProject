namespace BadCousins.Application.Booking;

public enum HourState
{
    Free,

    /// <summary>The hour has already started today.</summary>
    Passed,

    /// <summary>The hour is booked, or too close to a booking to leave the photographer time to rest.</summary>
    Taken,

    /// <summary>The hour is free, but a booking from the chosen start time cannot end with it.</summary>
    DoesNotFit
}
