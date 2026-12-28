using BadCousins.Application.Booking;
using BadCousins.Web.Authentication;
using BadCousins.Web.Links;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

[Authorize(Policy = DependencyInjection.OwnPasswordPolicy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CancelBookingModel(IPhotographerBookingService bookings, LinkTokens links) : PageModel
{
    public PhotographerBooking? Booking { get; private set; }

    public bool CanCancel { get; private set; }

    /// <summary>Null when the page is opened later, when it is no longer known whether an email was sent.</summary>
    public BookingEmailResult? Email { get; private set; }

    /// <summary>Asks for confirmation, or shows that the booking is cancelled or has started.</summary>
    public async Task<IActionResult> OnGetAsync([FromRoute] string token, CancellationToken cancellationToken)
    {
        if (links.Read(LinkKind.Booking, token) is not { } id)
        {
            return NotFound();
        }

        Booking = await bookings.FindAsync(User.GetPhotographerId(), id, cancellationToken);
        if (Booking is null)
        {
            return NotFound();
        }

        CanCancel = bookings.CanCancel(Booking);
        Email = Enum.TryParse<BookingEmailResult>(TempData[CancellationEmailKey(id)] as string, out var email)
            ? email
            : null;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] string token, CancellationToken cancellationToken)
    {
        if (links.Read(LinkKind.Booking, token) is not { } id)
        {
            return NotFound();
        }

        var email = await bookings.CancelAsync(User.GetPhotographerId(), id, cancellationToken);
        if (email is null)
        {
            return NotFound();
        }

        // The page reads the saved booking, so the cookie holds only the email's result and no customer details.
        TempData[CancellationEmailKey(id)] = email.ToString();
        return RedirectToPage(new { token });
    }

    // One key for each booking, so a result is never shown for another booking.
    private static string CancellationEmailKey(int bookingId) => $"CancellationEmail{bookingId}";
}
