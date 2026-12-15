using System.Net.Http.Json;
using Microsoft.Extensions.Logging;

namespace ProvisionerCore.Pelican;

public enum PowerSignal
{
    Start,
    Stop,
    Restart,
}

/// <summary>
/// Starts, stops and restarts servers. Pelican only exposes power actions in its client API, which takes a
/// client key rather than the application key. Renters own their servers, so the key is a root admin's.
/// </summary>
public class PelicanPowerClient(HttpClient http, PelicanOptions options, ILogger<PelicanPowerClient> logger)
{
    public async Task SendAsync(Guid serverUuid, PowerSignal signal, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(options.ApplicationKey))
        {
            logger.LogWarning("[dry-run] power {Signal} server {Uuid} (no-op)", signal, serverUuid);
            return;
        }
        if (string.IsNullOrWhiteSpace(options.ClientKey))
            throw new InvalidOperationException(
                "Pelican:ClientKey is not configured; create a client API key for a root admin panel user");

        using var req = new HttpRequestMessage(
            HttpMethod.Post, $"{options.Url.TrimEnd('/')}/api/client/servers/{serverUuid}/power");
        req.Headers.TryAddWithoutValidation("Accept", "application/json");
        req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {options.ClientKey}");
        req.Content = JsonContent.Create(new { signal = signal.ToString().ToLowerInvariant() });

        using var resp = await http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"Pelican power {signal} failed: {(int)resp.StatusCode} {await resp.Content.ReadAsStringAsync(ct)}");
    }
}
