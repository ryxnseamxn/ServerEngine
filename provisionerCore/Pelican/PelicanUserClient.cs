using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace ProvisionerCore.Pelican;

/// <summary>
/// Finds or creates each renter's panel account, which then owns their servers. Renters sign in to the panel with
/// Zitadel (deploy/panel/plugins/zitadel), and the panel links the sign-in to this account by its verified email.
/// </summary>
public class PelicanUserClient(HttpClient http, PelicanOptions options, ILogger<PelicanUserClient> logger)
{
    /// <summary>The panel user id for this Zitadel user, creating the account on their first rental.</summary>
    public async Task<int> EnsureUserAsync(string zitadelId, string email, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(options.ApplicationKey))
        {
            logger.LogWarning("[dry-run] EnsureUserAsync({Email}) -> 0", email);
            return 0;
        }

        var user = await FindByExternalIdAsync(zitadelId, ct) ?? await FindByEmailAsync(email, ct);
        if (user is { } id) return id;

        id = await CreateAsync(zitadelId, email, ct);
        logger.LogInformation("created panel user {UserId} for {Email}", id, email);
        return id;
    }

    private async Task<int?> FindByExternalIdAsync(string zitadelId, CancellationToken ct)
    {
        using var resp = await SendAsync(HttpMethod.Get, $"/api/application/users/external/{Uri.EscapeDataString(zitadelId)}", null, ct);
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        using var doc = await ReadAsync(resp, "find panel user", ct);
        return doc.RootElement.GetProperty("attributes").GetProperty("id").GetInt32();
    }

    // Pelican's email filter matches substrings, so the exact match is picked out here.
    private async Task<int?> FindByEmailAsync(string email, CancellationToken ct)
    {
        using var resp = await SendAsync(HttpMethod.Get, $"/api/application/users?filter[email]={Uri.EscapeDataString(email)}", null, ct);
        using var doc = await ReadAsync(resp, "find panel user", ct);
        foreach (var item in doc.RootElement.GetProperty("data").EnumerateArray())
        {
            var attrs = item.GetProperty("attributes");
            if (string.Equals(attrs.GetProperty("email").GetString(), email, StringComparison.OrdinalIgnoreCase))
                return attrs.GetProperty("id").GetInt32();
        }
        return null;
    }

    // Renters sign in with Zitadel only. The panel emails a set-password link when no password is given, so the
    // account gets a random one nobody knows instead.
    private async Task<int> CreateAsync(string zitadelId, string email, CancellationToken ct)
    {
        var body = new
        {
            email,
            username = email,
            external_id = zitadelId,
            password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        };
        using var resp = await SendAsync(HttpMethod.Post, "/api/application/users", JsonContent.Create(body), ct);
        using var doc = await ReadAsync(resp, "create panel user", ct);
        return doc.RootElement.GetProperty("attributes").GetProperty("id").GetInt32();
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, HttpContent? content, CancellationToken ct)
    {
        var req = new HttpRequestMessage(method, $"{options.Url.TrimEnd('/')}{path}") { Content = content };
        req.Headers.TryAddWithoutValidation("Accept", "application/json");
        req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {options.ApplicationKey}");
        return http.SendAsync(req, ct);
    }

    private static async Task<JsonDocument> ReadAsync(HttpResponseMessage resp, string what, CancellationToken ct)
    {
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            throw new HttpRequestException($"Pelican {what} failed: {(int)resp.StatusCode} {body}");
        return JsonDocument.Parse(body);
    }
}
