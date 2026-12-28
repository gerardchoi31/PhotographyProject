namespace BadCousins.Application.Booking;

public sealed record CalendarDay(DateOnly Date, bool IsToday, bool IsPast);
