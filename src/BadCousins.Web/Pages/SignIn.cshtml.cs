using System.Threading.RateLimiting;
using BadCousins.Application.Accounts;
using BadCousins.Web.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BadCousins.Web.Pages;

public sealed class SignInModel(IAccountService accounts, PartitionedRateLimiter<HttpContext> signInLimit) : PageModel
{
    [BindProperty]
    public string? Email { get; set; }

    [BindProperty]
    public string? Password { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public IActionResult OnGet() =>
        User.Identity is { IsAuthenticated: true } ? RedirectToPage("/Bookings") : Page();

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        using var attempt = signInLimit.AttemptAcquire(HttpContext);
        if (!attempt.IsAcquired)
        {
            Response.StatusCode = StatusCodes.Status429TooManyRequests;
            return ShowError("Too many attempts. Please wait five minutes and try again.");
        }

        var session = await accounts.SignInAsync(Email, Password, cancellationToken);
        if (session is null)
        {
            return ShowError("We couldn’t sign you in. Check your email and password and try again.");
        }

        await HttpContext.SignInAsync(session.ToPrincipal());

        if (session.MustChangePassword)
        {
            return RedirectToPage("/ChangePassword");
        }

        return Url.IsLocalUrl(ReturnUrl) ? LocalRedirect(ReturnUrl) : RedirectToPage("/Bookings");
    }

    private PageResult ShowError(string message)
    {
        ModelState.AddModelError(string.Empty, message);
        return Page();
    }
}
