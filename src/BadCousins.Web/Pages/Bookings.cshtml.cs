using BadCousins.Application.Booking;
using BadCousins.Web.Authentication;
using BadCousins.Web.Links;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

[Authorize(Policy = DependencyInjection.OwnPasswordPolicy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BookingsModel(IPhotographerBookingService bookings, LinkTokens links) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public bool Past { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool Cancelled { get; set; }

    public IReadOnlyList<PhotographerBooking> Bookings { get; private set; } = [];

    /// <summary>Listed bookings the photographer has just tried to approve, with what happened to the customer's email.</summary>
    public IReadOnlyList<(PhotographerBooking Booking, BookingEmailResult Email)> Approvals { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        // Only the signed-in identity decides whose bookings are shown.
        var photographerId = User.GetPhotographerId();

        Bookings = Cancelled ? await bookings.GetCancelledAsync(photographerId, cancellationToken)
            : Past ? await bookings.GetPastAsync(photographerId, cancellationToken)
            : await bookings.GetUpcomingAsync(photographerId, cancellationToken);
        Approvals = [..
            from booking in Bookings
            let email = TakeApprovalEmail(booking.Id)
            where email is not null
            select (booking, email.Value)];
    }

    public async Task<IActionResult> OnPostApproveAsync([FromQuery] string? token, CancellationToken cancellationToken)
    {
        if (links.Read(LinkKind.Booking, token) is not { } id)
        {
            return NotFound();
        }

        var email = await bookings.ApproveAsync(User.GetPhotographerId(), id, cancellationToken);
        if (email is null)
        {
            return NotFound();
        }

        // Only the result is kept in the cookie. The page reads the customer's details from the saved booking.
        TempData[ApprovalEmailKey(id)] = email.ToString();
        return RedirectToPage("/Bookings");
    }

    public bool CanCancel(PhotographerBooking booking) => bookings.CanCancel(booking);

    public bool CanApprove(PhotographerBooking booking) => bookings.CanApprove(booking);

    private BookingEmailResult? TakeApprovalEmail(int bookingId) =>
        Enum.TryParse<BookingEmailResult>(TempData[ApprovalEmailKey(bookingId)] as string, out var email) ? email : null;

    // One key for each booking, so a result is never shown for another booking.
    private static string ApprovalEmailKey(int bookingId) => $"ApprovalEmail{bookingId}";
}
