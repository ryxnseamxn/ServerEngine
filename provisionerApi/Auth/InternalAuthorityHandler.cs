namespace ProvisionerApi.Auth;

/// <summary>
/// Sends backchannel calls (discovery, token, userinfo, JWKS) for the public
/// authority to an in-network address instead. Zitadel resolves its instance
/// from the Host header, so the public host is kept on the request.
/// </summary>
public class InternalAuthorityHandler(Uri publicAuthority, Uri internalAuthority)
    : DelegatingHandler(new HttpClientHandler())
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.RequestUri is { } uri && uri.Authority == publicAuthority.Authority)
        {
            request.Headers.Host = publicAuthority.Authority;
            request.RequestUri = new UriBuilder(uri)
            {
                Scheme = internalAuthority.Scheme,
                Host = internalAuthority.Host,
                Port = internalAuthority.Port,
            }.Uri;
        }
        return base.SendAsync(request, ct);
    }
}
