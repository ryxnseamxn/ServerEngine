using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ProvisionerCore.Pelican;

/// <summary>What pairing creates in Pelican for a node that sits behind the relay.</summary>
public record PelicanNodeSpec(string Name, string Fqdn, int MemoryMB, int DiskMB, int CpuPercent);

/// <summary>Pelican's Application API for nodes: creating paired nodes, their port allocations and wings config.</summary>
public class PelicanNodeClient(HttpClient http, PelicanOptions options)
{
    const int WingsPort = 8080, SftpPort = 2022, ProxyPort = 443;

    /// <summary>Creates a node reached through the relay's HTTPS proxy and returns its Pelican id.</summary>
    public async Task<int> CreateNodeAsync(PelicanNodeSpec spec, CancellationToken ct)
    {
        var body = new
        {
            name = spec.Name,
            description = "Paired PC behind the relay",
            @public = true,
            fqdn = spec.Fqdn,
            scheme = "https",
            behind_proxy = true,
            memory = spec.MemoryMB, memory_overallocate = 0,
            disk = spec.DiskMB, disk_overallocate = 0,
            cpu = spec.CpuPercent, cpu_overallocate = 0,
            upload_size = 256,
            daemon_listen = WingsPort, daemon_sftp = SftpPort, daemon_connect = ProxyPort,
            daemon_base = "/var/lib/pelican/volumes",
            maintenance_mode = false,
        };
        using var resp = await SendAsync(HttpMethod.Post, "/api/application/nodes", body, ct);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        return doc.RootElement.GetProperty("attributes").GetProperty("id").GetInt32();
    }

    /// <summary>Adds allocations for a port range. They bind 0.0.0.0 in the VM; the alias is the address players use.</summary>
    public async Task AddAllocationsAsync(int nodeId, string alias, int firstPort, int count, CancellationToken ct)
    {
        var ports = count == 1 ? $"{firstPort}" : $"{firstPort}-{firstPort + count - 1}";
        var body = new { ip = "0.0.0.0", alias, ports = new[] { ports } };
        using var _ = await SendAsync(HttpMethod.Post, $"/api/application/nodes/{nodeId}/allocations", body, ct);
    }

    /// <summary>The node's wings configuration as JSON, which wings reads as its config.yml (JSON is YAML).</summary>
    /// <summary>
    /// The node's wings config as JSON that wings can read as YAML. The panel's PHP encoder escapes "/" as "\/", which
    /// YAML rejects, so the JSON is re-serialized without it.
    /// </summary>
    public async Task<string> GetConfigurationAsync(int nodeId, CancellationToken ct)
    {
        using var resp = await SendAsync(HttpMethod.Get, $"/api/application/nodes/{nodeId}/configuration", null, ct);
        var config = JsonNode.Parse(await resp.Content.ReadAsStringAsync(ct))!;
        return config.ToJsonString(new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    public async Task DeleteNodeAsync(int nodeId, CancellationToken ct)
    {
        using var _ = await SendAsync(HttpMethod.Delete, $"/api/application/nodes/{nodeId}", null, ct);
    }

    async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(options.ApplicationKey))
            throw new InvalidOperationException("pairing needs Pelican (no application key configured)");
        using var req = new HttpRequestMessage(method, $"{options.Url.TrimEnd('/')}{path}");
        req.Headers.TryAddWithoutValidation("Accept", "application/json");
        req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {options.ApplicationKey}");
        if (body is not null) req.Content = JsonContent.Create(body);
        var resp = await http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var error = await resp.Content.ReadAsStringAsync(ct);
            resp.Dispose();
            throw new HttpRequestException($"Pelican {method} {path} failed: {(int)resp.StatusCode} {error}");
        }
        return resp;
    }
}
