using BadCousins.Application.Booking;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

public sealed class BookModel(IBookingCalendarService bookingCalendar, IBookingTimeService bookingTimes)
    : PageModel
{
    public BookingCalendar Calendar { get; private set; } = new([], [], true);

    public BookingTimes Times { get; private set; } = new([], null);

    public bool IsRequestedMonthAvailable { get; private set; } = true;

    public bool IsRequestedTimeAvailable { get; private set; } = true;

    public void OnGet(int? year, int? month, TimeOnly? time)
    {
        // Unreadable values bind to null, so without these checks they would look like missing ones.
        var isMonthReadable = IsReadable(nameof(year)) && IsReadable(nameof(month));

        Calendar = isMonthReadable
            ? bookingCalendar.GetCalendar(year, month)
            : bookingCalendar.GetCalendar(null, null);
        IsRequestedMonthAvailable = isMonthReadable && Calendar.IsRequestedMonthAvailable;

        Times = bookingTimes.GetTimes(time);
        IsRequestedTimeAvailable = IsReadable(nameof(time)) && Times.Selected == time;
    }

    private bool IsReadable(string key) =>
        ModelState.GetFieldValidationState(key) != ModelValidationState.Invalid;
}
