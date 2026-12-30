namespace BadCousins.Application.Booking;

public interface IBookingTimeService
{
    /// <summary>Returns the hourly times that a booking can start at, from 9 am to 8 pm.</summary>
    IReadOnlyList<TimeOnly> GetStartTimes();

    /// <summary>Returns when a booking of that many hours ends, or null when that is after 9 pm.</summary>
    TimeOnly? GetEnd(TimeOnly start, int hours);

    /// <summary>Says whether the date is today and the time is earlier than now, so a booking cannot start then.</summary>
    bool HasPassedToday(DateOnly date, TimeOnly time);
}
