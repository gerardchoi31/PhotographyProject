using BadCousins.Application.Booking;
using BadCousins.Web.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

[Authorize(Policy = DependencyInjection.OwnPasswordPolicy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CancelBookingModel(IPhotographerBookingService bookings) : PageModel
{
    public PhotographerBooking? Booking { get; private set; }

    public bool CanCancel { get; private set; }

    /// <summary>Asks for confirmation, or shows that the booking is cancelled or has started.</summary>
    public async Task<IActionResult> OnGetAsync([FromRoute] int id, CancellationToken cancellationToken)
    {
        Booking = await bookings.FindAsync(User.GetPhotographerId(), id, cancellationToken);
        if (Booking is null)
        {
            return NotFound();
        }

        CanCancel = bookings.CanCancel(Booking);
        return Page();
    }

    // The page shows the result from the saved booking, so the customer's details need no cookie or address.
    public async Task<IActionResult> OnPostAsync([FromRoute] int id, CancellationToken cancellationToken) =>
        await bookings.CancelAsync(User.GetPhotographerId(), id, cancellationToken)
            ? RedirectToPage(new { id })
            : NotFound();
}
