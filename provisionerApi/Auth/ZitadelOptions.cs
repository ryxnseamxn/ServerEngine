namespace ProvisionerApi.Auth;

public class ZitadelOptions
{
    /// <summary>Public issuer URL, as the browser sees it.</summary>
    public string Authority { get; set; } = "";

    /// <summary>
    /// Optional in-network URL for server-to-Zitadel calls (e.g. http://zitadel-api:8080
    /// under compose, where the public localhost URL points back at this container).
    /// </summary>
    public string? InternalUrl { get; set; }

    public string ClientId { get; set; } = "";

    /// <summary>Only needed when the Zitadel app uses client-secret auth instead of PKCE.</summary>
    public string? ClientSecret { get; set; }
}
