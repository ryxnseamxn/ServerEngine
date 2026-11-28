using System.Security.Claims;
using ProvisionerApi.Auth;
using ProvisionerCore.Pelican;

namespace ProvisionerApi.Endpoints;

public record SystemInfoDto(string Mode);

public record MeDto(string Name, string? Email, bool IsAdmin);

public static class SystemEndpoints
{
    public static void MapSystemEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/system", (PelicanOptions options) =>
            Results.Ok(new SystemInfoDto(
                string.IsNullOrWhiteSpace(options.ApplicationKey) ? "dry-run" : "real")));

        app.MapGet("/me", (ClaimsPrincipal user) =>
            Results.Ok(new MeDto(user.Identity?.Name ?? "", user.FindFirstValue("email"), user.IsInRole(AdminRole.Name))));
    }
}
