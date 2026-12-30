namespace BadCousins.Application.Booking;

/// <summary>How long a booking lasts, without the photographer's hour of rest.</summary>
public static class BookingLength
{
    /// <summary>For a photographer who has no event types to choose from.</summary>
    public const int HoursWithoutEventType = 2;

    public static int GetHours(BookingEventType? eventType) => eventType?.Hours ?? HoursWithoutEventType;

    /// <summary>The length in words, such as "1 hour", "2 hours" or "2 hours 30 minutes".</summary>
    public static string Describe(TimeSpan length)
    {
        var hours = Count((int)length.TotalHours, "hour");
        var minutes = Count(length.Minutes, "minute");

        return length.Minutes == 0 ? hours
            : length < TimeSpan.FromHours(1) ? minutes
            : $"{hours} {minutes}";
    }

    private static string Count(int number, string unit) => number == 1 ? $"1 {unit}" : $"{number} {unit}s";
}
