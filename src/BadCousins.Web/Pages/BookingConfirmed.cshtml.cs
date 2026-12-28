using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

public sealed class BookingConfirmedModel : PageModel
{
    public const string SummaryKey = "BookingSummary";

    public string? Summary { get; private set; }

    public IActionResult OnGet()
    {
        // Peek keeps the summary, so refreshing the page still shows it.
        Summary = TempData.Peek(SummaryKey) as string;

        return Summary is null ? RedirectToPage("/Book") : Page();
    }
}
