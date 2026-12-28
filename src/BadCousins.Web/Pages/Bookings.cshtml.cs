using BadCousins.Application.Booking;
using BadCousins.Web.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

[Authorize(Policy = DependencyInjection.OwnPasswordPolicy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BookingsModel(IPhotographerBookingService bookings) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public bool Past { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool Cancelled { get; set; }

    public IReadOnlyList<PhotographerBooking> Bookings { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        // Only the signed-in identity decides whose bookings are shown.
        var photographerId = User.GetPhotographerId();

        Bookings = Cancelled ? await bookings.GetCancelledAsync(photographerId, cancellationToken)
            : Past ? await bookings.GetPastAsync(photographerId, cancellationToken)
            : await bookings.GetUpcomingAsync(photographerId, cancellationToken);
    }

    public async Task<IActionResult> OnPostApproveAsync([FromQuery] int id, CancellationToken cancellationToken) =>
        await bookings.ApproveAsync(User.GetPhotographerId(), id, cancellationToken)
            ? RedirectToPage("/Bookings")
            : NotFound();

    public bool CanCancel(PhotographerBooking booking) => bookings.CanCancel(booking);

    public bool CanApprove(PhotographerBooking booking) => bookings.CanApprove(booking);
}
