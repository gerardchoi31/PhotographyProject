namespace BadCousins.Application.Booking;

public enum HourState
{
    Free,

    /// <summary>The hour has already started today.</summary>
    Passed,

    /// <summary>A booking from this hour would meet another, or leave the photographer no time to rest.</summary>
    Taken,

    /// <summary>A booking from this hour would end after closing time.</summary>
    EndsTooLate
}
