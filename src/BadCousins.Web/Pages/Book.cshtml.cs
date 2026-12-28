using System.Globalization;
using BadCousins.Application.Booking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

public sealed class BookModel(
    IBookingCalendarService bookingCalendar, IBookingTimeService bookingTimes, IBookingService bookings)
    : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Year { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? Month { get; set; }

    [BindProperty(SupportsGet = true)]
    public TimeOnly? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public TimeOnly? To { get; set; }

    [BindProperty]
    public DateOnly? Date { get; set; }

    [BindProperty]
    public int? PhotographerId { get; set; }

    /// <summary>The ID in a Book now link's address. A bookable one locks the page, whatever the form says.</summary>
    [FromQuery(Name = "photographerId")]
    public int? LinkedPhotographerId { get; set; }

    [BindProperty]
    public string? FirstName { get; set; }

    [BindProperty]
    public string? LastName { get; set; }

    [BindProperty]
    public string? Email { get; set; }

    [BindProperty]
    public string? Phone { get; set; }

    public BookingCalendar Calendar { get; private set; } = new([], [], true);

    public BookingTimes Times { get; private set; } = new([], [], null, null);

    public IReadOnlyList<BookingPhotographer> Photographers { get; private set; } = [];

    public BookingPhotographer? LockedPhotographer { get; private set; }

    public bool IsLinkedPhotographerAvailable { get; private set; } = true;

    public bool IsRequestedMonthAvailable { get; private set; } = true;

    public bool AreRequestedTimesAvailable { get; private set; } = true;

    public bool IsChosenDateShown { get; private set; } = true;

    public Task OnGetAsync(CancellationToken cancellationToken) => ShowMonthsAsync(cancellationToken);

    /// <summary>Changes the months shown and keeps what the visitor has entered, without booking.</summary>
    public Task OnPostMonthsAsync(CancellationToken cancellationToken) => ShowMonthsAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);

        var errors = await bookings.BookAsync(
            new BookingRequest(Date, From, To, PhotographerId, FirstName, LastName, Email, Phone),
            cancellationToken);

        if (errors.Count == 0)
        {
            // Kept in TempData, an encrypted cookie, so the address shows nothing about the booking.
            TempData[BookingConfirmedModel.SummaryKey] = DescribeBooking();
            return RedirectToPage("/BookingConfirmed");
        }

        foreach (var error in errors)
        {
            ModelState.AddModelError(error.Field, error.Message);
        }

        if (Date is { } date && !IsShown(date))
        {
            Calendar = bookingCalendar.GetCalendar(date.Year, date.Month);
        }

        return Page();
    }

    private async Task ShowMonthsAsync(CancellationToken cancellationToken)
    {
        var areTimesReadable = IsReadable(nameof(From)) && IsReadable(nameof(To));

        await LoadAsync(cancellationToken);

        AreRequestedTimesAvailable = areTimesReadable && Times.From == From && Times.To == To;
        From = Times.From;
        To = Times.To;

        if (Date is { } date && !IsShown(date))
        {
            IsChosenDateShown = false;
            Date = null;
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        // Unreadable values bind to null, so without these checks they would look like missing ones.
        var isMonthReadable = IsReadable(nameof(Year)) && IsReadable(nameof(Month));
        var isPhotographerReadable = IsReadable(nameof(PhotographerId));

        Calendar = isMonthReadable
            ? bookingCalendar.GetCalendar(Year, Month)
            : bookingCalendar.GetCalendar(null, null);
        IsRequestedMonthAvailable = isMonthReadable && Calendar.IsRequestedMonthAvailable;
        Times = bookingTimes.GetTimes(From, To);
        Photographers = await bookings.GetPhotographersAsync(cancellationToken);
        LockedPhotographer = Photographers.SingleOrDefault(photographer => photographer.Id == LinkedPhotographerId);
        IsLinkedPhotographerAvailable =
            LockedPhotographer is not null || (isPhotographerReadable && LinkedPhotographerId is null);
        PhotographerId = LockedPhotographer?.Id ?? PhotographerId;

        // The page has its own messages for unreadable values, so the framework's are not shown.
        ModelState.Clear();
    }

    private bool IsReadable(string key) =>
        ModelState.GetFieldValidationState(key) != ModelValidationState.Invalid;

    private bool IsShown(DateOnly date) =>
        Calendar.Months.Any(month => month.FirstDay.Year == date.Year && month.FirstDay.Month == date.Month);

    private string DescribeBooking()
    {
        var photographer = Photographers.Single(p => p.Id == PhotographerId).Name;

        return string.Create(
            CultureInfo.InvariantCulture, $"{Date:dddd d MMMM yyyy}, {From:h:mm tt} to {To:h:mm tt}, with {photographer}.");
    }
}
