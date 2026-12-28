using BadCousins.Application.Accounts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Diagnostics;

namespace BadCousins.Web.Authentication;

internal static class DependencyInjection
{
    /// <summary>Policy for pages that stay closed until the photographer has replaced a temporary password.</summary>
    public const string OwnPasswordPolicy = "OwnPassword";

    public static IServiceCollection AddPhotographerSignIn(this IServiceCollection services)
    {
        services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/SignIn";
                // The only signed-in photographers refused a page are those who must change their password.
                options.AccessDeniedPath = "/ChangePassword";
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = false;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.Events.OnValidatePrincipal = EndReplacedSessionAsync;
            });
        services.AddAuthorizationBuilder()
            .AddPolicy(OwnPasswordPolicy, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(PhotographerIdentity.MustChangePasswordClaim, bool.FalseString));
        services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);

        return services.AddSingleton(_ => SignInLimit.Create());
    }

    private static async Task EndReplacedSessionAsync(CookieValidatePrincipalContext context)
    {
        // The error page must still appear when the database is what failed, so it is shown signed out.
        if (context.HttpContext.Features.Get<IExceptionHandlerFeature>() is not null)
        {
            context.RejectPrincipal();
            return;
        }

        var accounts = context.HttpContext.RequestServices.GetRequiredService<IAccountService>();

        if (!await accounts.IsCurrentAsync(context.Principal!.ToSession(), context.HttpContext.RequestAborted))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        }
    }
}
