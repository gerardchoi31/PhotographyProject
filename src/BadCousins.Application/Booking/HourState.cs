namespace BadCousins.Application.Booking;

public enum HourState
{
    Free,

    /// <summary>The hour has already started today.</summary>
    Passed,

    Taken,

    /// <summary>The hour is free, but a booking from the chosen start time cannot end with it.</summary>
    DoesNotFit
}
