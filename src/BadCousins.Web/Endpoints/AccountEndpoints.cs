using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;

namespace BadCousins.Web.Endpoints;

internal static class AccountEndpoints
{
    public const string SignOutRoute = "SignOut";

    public static void MapAccountEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapPost("/SignOut", SignOutAsync).WithName(SignOutRoute);

    private static async Task<IResult> SignOutAsync(HttpContext context, IAntiforgery antiforgery)
    {
        // Once a session has ended its token no longer matches, and there is nothing left to protect.
        if (context.User.Identity is { IsAuthenticated: true })
        {
            if (!await antiforgery.IsRequestValidAsync(context))
            {
                return Results.BadRequest();
            }

            await context.SignOutAsync();
        }

        return Results.LocalRedirect("/");
    }
}
