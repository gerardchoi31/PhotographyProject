namespace BadCousins.Application.Booking;

/// <summary>Each week has seven entries, Sunday first. Entries outside the month are null.</summary>
public sealed record CalendarMonth(DateOnly FirstDay, IReadOnlyList<IReadOnlyList<CalendarDay?>> Weeks);
