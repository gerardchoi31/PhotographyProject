using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

public sealed class BookingConfirmedModel : PageModel
{
    public const string SummaryKey = "BookingSummary";
    public const string EventTypeKey = "BookingEventType";
    public const string IsEmailedKey = "BookingIsEmailed";

    public string? Summary { get; private set; }

    /// <summary>The event type and its price when booked, or null when none was chosen.</summary>
    public string? EventType { get; private set; }

    public bool IsEmailed { get; private set; }

    public IActionResult OnGet()
    {
        // Peek keeps the values, so refreshing the page still shows them.
        Summary = TempData.Peek(SummaryKey) as string;
        EventType = TempData.Peek(EventTypeKey) as string;
        IsEmailed = TempData.Peek(IsEmailedKey) is true;

        return Summary is null ? RedirectToPage("/Book") : Page();
    }
}
