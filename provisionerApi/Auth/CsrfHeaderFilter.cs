namespace ProvisionerApi.Auth;

/// <summary>
/// Requires a custom header on API calls. Browsers won't let another site add
/// one without a CORS preflight (which this app never approves), so cookie-
/// authenticated requests forged from elsewhere are rejected.
/// </summary>
public class CsrfHeaderFilter : IEndpointFilter
{
    public const string HeaderName = "X-CSRF";

    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        context.HttpContext.Request.Headers.ContainsKey(HeaderName)
            ? next(context)
            : ValueTask.FromResult<object?>(Results.BadRequest($"missing {HeaderName} header"));
}
