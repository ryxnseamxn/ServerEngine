using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using ProvisionerApi.Auth;

namespace ProvisionerApi.Pairing;

public static class PairingRateLimits
{
    /// <summary>
    /// Anonymous pairing calls share one budget (behind Railway's proxy every caller has the same address). Approval
    /// lookups are limited per user, so nobody can guess someone else's user code and pull their PC into an account.
    /// </summary>
    public static IServiceCollection AddPairingRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddFixedWindowLimiter(PairingEndpoints.StartLimit, w =>
            {
                w.PermitLimit = 120;
                w.Window = TimeSpan.FromMinutes(1);
            });
            o.AddPolicy(PairingEndpoints.OwnerLimit, ctx => RateLimitPartition.GetFixedWindowLimiter(
                ctx.User.Identity?.IsAuthenticated == true ? ctx.User.GetSubject() : "anonymous",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
        });
}
