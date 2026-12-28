using System.Threading.RateLimiting;
using BadCousins.Application.Accounts;
using BadCousins.Web.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

[Authorize]
public sealed class ChangePasswordModel(IAccountService accounts, PartitionedRateLimiter<HttpContext> signInLimit)
    : PageModel
{
    [BindProperty]
    public string? CurrentPassword { get; set; }

    [BindProperty]
    public string? NewPassword { get; set; }

    [BindProperty]
    public string? ConfirmPassword { get; set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        using var attempt = signInLimit.AttemptAcquire(HttpContext);
        if (!attempt.IsAcquired)
        {
            Response.StatusCode = StatusCodes.Status429TooManyRequests;
            ModelState.AddModelError(string.Empty, "Too many attempts. Please wait five minutes and try again.");
            return Page();
        }

        var result = await accounts.ChangePasswordAsync(
            User.GetPhotographerId(),
            new PasswordChange(CurrentPassword, NewPassword, ConfirmPassword),
            cancellationToken);

        if (result.Session is { } session)
        {
            // Replaces this browser's cookie, which ended with the old password like every other session.
            await HttpContext.SignInAsync(session.ToPrincipal());
            return RedirectToPage("/Bookings");
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Field, error.Message);
        }

        return Page();
    }
}
