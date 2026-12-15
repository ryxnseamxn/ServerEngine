using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace ProvisionerApi.Auth;

/// <summary>
/// Backend-for-frontend auth: the server runs the OIDC code flow against
/// Zitadel and the browser only ever holds an encrypted, HttpOnly session cookie.
/// </summary>
public static class AuthSetup
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);

    public static IServiceCollection AddZitadelAuth(this IServiceCollection services, IConfiguration config)
    {
        var zitadel = config.GetSection("Zitadel").Get<ZitadelOptions>()
            ?? throw new InvalidOperationException("Zitadel is not configured");

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(ConfigureCookie)
            .AddOpenIdConnect(o => ConfigureOidc(o, zitadel));
        services.AddAuthorizationBuilder()
            .AddPolicy(AdminRole.Name, p => p.RequireRole(AdminRole.Name));
        return services;
    }

    private static void ConfigureCookie(CookieAuthenticationOptions o)
    {
        o.Cookie.Name = "provisioner_session";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.ExpireTimeSpan = SessionLifetime;
        o.SlidingExpiration = true;
        // The SPA calls the API with fetch; answer with status codes it can act on, not redirects.
        o.Events.OnRedirectToLogin = ctx => WriteStatus(ctx.Response, StatusCodes.Status401Unauthorized);
        o.Events.OnRedirectToAccessDenied = ctx => WriteStatus(ctx.Response, StatusCodes.Status403Forbidden);
    }

    private static void ConfigureOidc(OpenIdConnectOptions o, ZitadelOptions zitadel)
    {
        var authority = new Uri(zitadel.Authority);
        o.Authority = zitadel.Authority;
        o.RequireHttpsMetadata = !authority.IsLoopback;
        o.ClientId = zitadel.ClientId;
        o.ClientSecret = zitadel.ClientSecret;
        o.ResponseType = "code";
        o.Scope.Add("email");
        o.MapInboundClaims = false;
        o.TokenValidationParameters.NameClaimType = "name";
        o.TokenValidationParameters.RoleClaimType = ZitadelRolesClaimAction.RoleClaimType;
        o.GetClaimsFromUserInfoEndpoint = true;
        // Roles come from userinfo; the project needs "Assert Roles on Authentication" enabled.
        o.ClaimActions.Add(new ZitadelRolesClaimAction());
        // The panel account is created for this email, so only a verified one will do.
        o.ClaimActions.MapUniqueJsonKey("email_verified", "email_verified");
        // Keeps the id_token so sign-out can pass it to Zitadel as id_token_hint.
        o.SaveTokens = true;

        if (!string.IsNullOrWhiteSpace(zitadel.InternalUrl))
            o.BackchannelHttpHandler = new InternalAuthorityHandler(authority, new Uri(zitadel.InternalUrl));

        o.Events.OnRemoteFailure = ctx =>
        {
            ctx.Response.Redirect($"/?authError={Uri.EscapeDataString(ctx.Failure?.Message ?? "sign-in failed")}");
            ctx.HandleResponse();
            return Task.CompletedTask;
        };
    }

    private static Task WriteStatus(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}
