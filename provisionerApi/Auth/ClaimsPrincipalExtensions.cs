using System.Security.Claims;

namespace ProvisionerApi.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The Zitadel user id (OIDC "sub"); stable across Google/GitHub/password sign-ins.</summary>
    public static string GetSubject(this ClaimsPrincipal user) =>
        user.FindFirstValue("sub") ?? throw new InvalidOperationException("authenticated user has no sub claim");
}
