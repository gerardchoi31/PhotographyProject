using System.Globalization;
using BadCousins.Application.Booking;
using BadCousins.Web.Display;
using BadCousins.Web.Limits;
using BadCousins.Web.Links;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

public sealed class BookModel(
    IBookingCalendarService bookingCalendar,
    IBookingAvailabilityService bookingAvailability,
    IBookingService bookings,
    BookingLimit limit,
    LinkTokens links) : PageModel
{
    private static readonly string[] _choiceFields = [nameof(PhotographerId), nameof(Date), nameof(From), nameof(To)];

    // About no field, so it is only in the page's list of errors and does not open the popup over it.
    private static readonly BookingError _limitReached = new(
        "", "Too many bookings have been made from your network in the last 24 hours. Please try again tomorrow.");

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

    // Only from the form: the address has a token under the same name.
    [BindProperty]
    [FromForm]
    public int? PhotographerId { get; set; }

    /// <summary>The token in a Book now link's address. A bookable one locks the page, whatever the form says.</summary>
    [FromQuery(Name = "photographerId")]
    public string? LinkedPhotographerToken { get; set; }

    [BindProperty]
    public string? FirstName { get; set; }

    [BindProperty]
    public string? LastName { get; set; }

    [BindProperty]
    public string? Email { get; set; }

    [BindProperty]
    public string? Phone { get; set; }

    [BindProperty]
    public int? EventTypeId { get; set; }

    public BookingCalendar Calendar { get; private set; } = new([], [], true);

    public BookingAvailability Availability { get; private set; } =
        new(new HashSet<DateOnly>(), false, [], [], null, null, null);

    public IReadOnlyList<BookingPhotographer> Photographers { get; private set; } = [];

    /// <summary>The photographer whose taken times are shown.</summary>
    public BookingPhotographer? ChosenPhotographer { get; private set; }

    /// <summary>What the chosen photographer can be booked for.</summary>
    public IReadOnlyList<BookingEventType> EventTypes { get; private set; } = [];

    public BookingPhotographer? LockedPhotographer { get; private set; }

    /// <summary>The token for the form's addresses, or null when the page is not locked.</summary>
    public string? LockedPhotographerToken => LockedPhotographer is null ? null : LinkedPhotographerToken;

    public bool IsLinkedPhotographerAvailable { get; private set; } = true;

    public bool IsRequestedMonthAvailable { get; private set; } = true;

    public bool AreRequestedTimesAvailable { get; private set; } = true;

    public bool IsChosenDateShown { get; private set; } = true;

    public bool IsChosenDateFree { get; private set; } = true;

    /// <summary>Messages about the photographer, date and times, which are chosen outside the details popup.</summary>
    public IReadOnlyList<string> ChoiceErrors { get; private set; } = [];

    public bool HasDetailsError { get; private set; }

    /// <summary>The date whose hours are shown, which can be a fully booked one.</summary>
    public DateOnly? HoursDate => IsChosenDateFree ? Availability.Date : Date;

    /// <summary>The name and the price in pesos, such as "Wedding (₱30,000)", or only the name when there is no price.</summary>
    public static string DescribeEventType(BookingEventType eventType) =>
        eventType.Price is { } price
            ? $"{eventType.Name} ({Price.Describe(price)})"
            : eventType.Name;

    public Task OnGetAsync(CancellationToken cancellationToken) => ShowMonthsAsync(cancellationToken);

    /// <summary>Changes the months shown and keeps what the visitor has entered, without booking.</summary>
    public Task OnPostMonthsAsync(CancellationToken cancellationToken) => ShowMonthsAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);

        var result = await BookWithinLimitAsync(cancellationToken);

        var errors = result.Errors;

        if (errors.Count == 0)
        {
            // Kept in TempData, an encrypted cookie, so the address shows nothing about the booking.
            TempData[BookingConfirmedModel.SummaryKey] = DescribeBooking();
            TempData[BookingConfirmedModel.IsEmailedKey] = result.IsCustomerEmailed;
            return RedirectToPage("/BookingConfirmed");
        }

        foreach (var error in errors)
        {
            ModelState.AddModelError(error.Field, error.Message);
        }

        ChoiceErrors = [.. errors.Where(error => _choiceFields.Contains(error.Field)).Select(error => error.Message)];
        HasDetailsError = errors.Any(error => error != _limitReached && !_choiceFields.Contains(error.Field));

        if (Date is { } date && !IsShown(date))
        {
            Calendar = bookingCalendar.GetCalendar(date.Year, date.Month);
        }

        // Loaded after the attempt, so a time taken meanwhile is crossed out.
        await ShowAvailabilityAsync(cancellationToken);
        await ShowEventTypesAsync(cancellationToken);

        return Page();
    }

    private async Task<BookingResult> BookWithinLimitAsync(CancellationToken cancellationToken)
    {
        var address = HttpContext.Connection.RemoteIpAddress;

        if (!limit.TryTake(address))
        {
            return new([_limitReached], IsCustomerEmailed: false);
        }

        var isSaved = false;

        try
        {
            var result = await bookings.BookAsync(
                new BookingRequest(Date, From, To, PhotographerId, FirstName, LastName, Email, Phone, EventTypeId),
                cancellationToken);
            isSaved = result.Errors.Count == 0;
            return result;
        }
        finally
        {
            if (!isSaved)
            {
                limit.GiveBack(address);
            }
        }
    }

    private async Task ShowMonthsAsync(CancellationToken cancellationToken)
    {
        var areTimesReadable = !HasError(nameof(From)) && !HasError(nameof(To));

        await LoadAsync(cancellationToken);

        if (Date is { } date && !(IsShown(date) && bookingCalendar.IsDateAvailable(date)))
        {
            IsChosenDateShown = false;
            Date = null;
        }

        await ShowAvailabilityAsync(cancellationToken);
        AreRequestedTimesAvailable &= areTimesReadable;
        await ShowEventTypesAsync(cancellationToken);
    }

    private async Task ShowEventTypesAsync(CancellationToken cancellationToken) =>
        EventTypes = ChosenPhotographer is { } photographer
            ? await bookings.GetEventTypesAsync(photographer.Id, cancellationToken)
            : [];

    private async Task ShowAvailabilityAsync(CancellationToken cancellationToken)
    {
        Availability = await bookingAvailability.GetAvailabilityAsync(
            Calendar, new BookingChoice(ChosenPhotographer?.Id, Date, From, To), cancellationToken);

        // A field that already has an error needs no notice as well.
        IsChosenDateFree = Availability.Date == Date || HasError(nameof(Date));
        AreRequestedTimesAvailable = (Availability.From == From && Availability.To == To)
            || !IsChosenDateFree || HasError(nameof(From)) || HasError(nameof(To));
        From = Availability.From;
        To = Availability.To;
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        // Unreadable values bind to null, so without these checks they would look like missing ones.
        var isMonthReadable = !HasError(nameof(Year)) && !HasError(nameof(Month));
        var isPhotographerReadable = !HasError(nameof(PhotographerId));

        Calendar = isMonthReadable
            ? bookingCalendar.GetCalendar(Year, Month)
            : bookingCalendar.GetCalendar(null, null);
        IsRequestedMonthAvailable = isMonthReadable && Calendar.IsRequestedMonthAvailable;
        Photographers = await bookings.GetPhotographersAsync(cancellationToken);
        var linkedPhotographerId = links.Read(LinkKind.Photographer, LinkedPhotographerToken);
        LockedPhotographer = Photographers.SingleOrDefault(photographer => photographer.Id == linkedPhotographerId);
        IsLinkedPhotographerAvailable =
            LockedPhotographer is not null || (isPhotographerReadable && LinkedPhotographerToken is null);
        PhotographerId = LockedPhotographer?.Id ?? PhotographerId;
        ChosenPhotographer = Photographers.SingleOrDefault(photographer => photographer.Id == PhotographerId);

        // The page has its own messages for unreadable values, so the framework's are not shown.
        ModelState.Clear();
    }

    private bool HasError(string key) =>
        ModelState.GetFieldValidationState(key) == ModelValidationState.Invalid;

    private bool IsShown(DateOnly date) =>
        Calendar.Months.Any(month => month.FirstDay.Year == date.Year && month.FirstDay.Month == date.Month);

    private string DescribeBooking()
    {
        var photographer = Photographers.Single(p => p.Id == PhotographerId).Name;

        return string.Create(
            CultureInfo.InvariantCulture, $"{Date:dddd d MMMM yyyy}, {From:h:mm tt} to {To:h:mm tt}, with {photographer}.");
    }
}
