using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.OAuth.Claims;

namespace ProvisionerApi.Auth;

/// <summary>
/// Zitadel returns project roles as one JSON object keyed by role,
/// e.g. { "admin": { "orgId": "orgDomain" } }. Flatten it into one role claim
/// per key so the standard RequireRole/IsInRole checks work.
/// </summary>
public class ZitadelRolesClaimAction() : ClaimAction(RoleClaimType, ClaimValueTypes.String)
{
    public const string RoleClaimType = "role";
    private const string ProjectRolesKey = "urn:zitadel:iam:org:project:roles";

    public override void Run(JsonElement userData, ClaimsIdentity identity, string issuer)
    {
        if (!userData.TryGetProperty(ProjectRolesKey, out var roles) || roles.ValueKind != JsonValueKind.Object)
            return;

        foreach (var role in roles.EnumerateObject())
            identity.AddClaim(new Claim(ClaimType, role.Name, ValueType, issuer));
    }
}
