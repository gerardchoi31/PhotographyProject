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

    public IReadOnlyList<PhotographerBooking> Bookings { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        // Only the signed-in identity decides whose bookings are shown.
        var photographerId = User.GetPhotographerId();

        Bookings = Past
            ? await bookings.GetPastAsync(photographerId, cancellationToken)
            : await bookings.GetUpcomingAsync(photographerId, cancellationToken);
    }
}
