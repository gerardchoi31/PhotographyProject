using System.Net;
using System.Threading.RateLimiting;

namespace BadCousins.Web.Authentication;

/// <summary>
/// Limits password attempts by network address. Limiting by email instead would let anyone lock a photographer out.
/// </summary>
internal static class SignInLimit
{
    private const int Attempts = 10;

    private static readonly TimeSpan _window = TimeSpan.FromMinutes(5);

    public static PartitionedRateLimiter<HttpContext> Create() =>
        PartitionedRateLimiter.Create<HttpContext, IPAddress>(context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress ?? IPAddress.None,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = Attempts, Window = _window }));
}
