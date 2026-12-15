using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace ProvisionerCore.Pelican;

public class PelicanApplicationClient(
    HttpClient http,
    PelicanOptions options,
    ILogger<PelicanApplicationClient> logger)
    : IPelicanClient
{
    private readonly bool _dryRun = string.IsNullOrWhiteSpace(options.ApplicationKey);

    public bool DryRun => _dryRun;

    private void EnsureReal()
    {
        if (_dryRun)
            throw new InvalidOperationException(
                "PelicanApplicationClient is in dry-run mode (no Pelican API key configured).");
    }

    private HttpRequestMessage Request(HttpMethod method, string path)
    {
        var req = new HttpRequestMessage(method, $"{options.Url.TrimEnd('/')}{path}");
        req.Headers.TryAddWithoutValidation("Accept", "application/json");
        if (!_dryRun)
            req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {options.ApplicationKey}");
        return req;
    }

    private static string? FindString(JsonElement el, params string[] path)
    {
        JsonElement? cur = el;
        foreach (var key in path)
        {
            if (cur is not { } c || !c.TryGetProperty(key, out var next)) return null;
            cur = next;
        }
        return cur?.ValueKind == JsonValueKind.String ? cur?.GetString() : null;
    }

    // Allocations bind to 0.0.0.0 inside the node; the alias is the address players use (the relay's public IP).
    private static string? PublicIp(JsonElement allocation) =>
        FindString(allocation, "alias") is { Length: > 0 } alias ? alias : FindString(allocation, "ip");

    public Task<IReadOnlyList<PelicanAllocation>> ListFreeAllocationsAsync(int nodeId, CancellationToken ct = default)
    {
        if (_dryRun)
        {
            var free = DryAllocations().Where(a => a.ServerId is null)
                .Select(a => new PelicanAllocation { Id = a.Id, Ip = a.Ip, Port = a.Port, ServerId = null })
                .ToList();
            logger.LogWarning("[dry-run] ListFreeAllocationsAsync({NodeId}) -> {Count} synthetic allocations",
                nodeId, free.Count);
            return Task.FromResult<IReadOnlyList<PelicanAllocation>>(free);
        }

        return ListFreeAllocationsRealAsync(nodeId, ct);
    }

    private async Task<IReadOnlyList<PelicanAllocation>> ListFreeAllocationsRealAsync(int nodeId, CancellationToken ct)
    {
        using var req = Request(HttpMethod.Get, $"/api/application/nodes/{nodeId}/allocations");
        using var resp = await http.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();
        var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var list = new List<PelicanAllocation>();
        if (!doc.RootElement.TryGetProperty("data", out var data)) return list;
        foreach (var item in data.EnumerateArray())
        {
            var attrs = item.TryGetProperty("attributes", out var a) ? a : item;
            // Pelican marks taken allocations with `assigned: true` (the
            // Pterodactyl-style nullable `server_id` is not always present).
            if (attrs.TryGetProperty("assigned", out var aflag)
                && aflag.ValueKind == JsonValueKind.True)
            {
                continue;
            }
            int? serverId = attrs.TryGetProperty("server_id", out var sid) && sid.ValueKind == JsonValueKind.Number
                ? sid.GetInt32()
                : null;
            int id = attrs.TryGetProperty("id", out var idp) ? idp.GetInt32() : 0;
            string ip = PublicIp(attrs) ?? "0.0.0.0";
            int port = attrs.TryGetProperty("port", out var pp) ? pp.GetInt32() : 0;
            if (serverId is null) list.Add(new PelicanAllocation { Id = id, Ip = ip, Port = port });
        }
        return list.OrderBy(a => a.Port).ToList();
    }

    public async Task<string> GetEggStartupAsync(int eggId, CancellationToken ct = default)
    {
        if (_dryRun) return "java -Xms128M -jar {{SERVER_JARFILE}}";
        using var req = Request(HttpMethod.Get, $"/api/application/eggs/{eggId}");
        using var resp = await http.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            throw new HttpRequestException($"Pelican get egg {eggId} failed: {(int)resp.StatusCode} {body}");
        using var doc = JsonDocument.Parse(body);
        return FindString(doc.RootElement, "attributes", "startup")
            ?? throw new InvalidOperationException($"Pelican egg {eggId} has no startup command");
    }

    public async Task<PelicanServerInfo> CreateServerAsync(PelicanCreateServerRequest request, CancellationToken ct = default)
    {
        if (_dryRun)
        {
            var allocs = DryAllocations();
            var defaultAlloc = allocs.FirstOrDefault(a => a.ServerId is null)
                ?? throw new InvalidOperationException("no free allocations (dry-run)");
            var serverId = defaultAlloc.Id; // reuse the allocation port as the synthetic server id
            allocs[allocs.IndexOf(defaultAlloc)] = defaultAlloc with { ServerId = serverId };
            var uuid = Guid.NewGuid();
            _dryServers.Add((serverId, $"{defaultAlloc.Ip}:{defaultAlloc.Port}"));
            logger.LogWarning("[dry-run] CreateServerAsync({Name}) -> server {ServerId} on {Address}",
                request.Name, serverId, $"{defaultAlloc.Ip}:{defaultAlloc.Port}");
            return new PelicanServerInfo
            {
                Id = serverId, Uuid = uuid,
                Address = $"{defaultAlloc.Ip}:{defaultAlloc.Port}",
                Status = "running",
            };
        }

        using var req = Request(HttpMethod.Post, "/api/application/servers");
        req.Content = JsonContent.Create(request, options: Json.Options);
        using var resp = await http.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        // Pelican rolls the server back when it can't reach the node's wings, so the create is safe to retry.
        if (resp.StatusCode == System.Net.HttpStatusCode.InternalServerError && body.Contains("\"ConnectionException\""))
            throw new NodeUnreachableException();
        if (!resp.IsSuccessStatusCode)
            throw new HttpRequestException($"Pelican create server failed: {(int)resp.StatusCode} {body}");
        return ParseServerInfo(body);
    }

    public Task<PelicanServerInfo> GetServerAsync(int serverId, CancellationToken ct = default)
    {
        if (_dryRun)
        {
            var found = _dryServers.FirstOrDefault(s => s.Id == serverId);
            return Task.FromResult(new PelicanServerInfo
            {
                Id = serverId,
                Uuid = Guid.Empty,
                Address = found.Id == 0 ? "0.0.0.0:0" : found.Address,
                Status = "running",
            });
        }
        return GetServerRealAsync(serverId, ct);
    }

    private async Task<PelicanServerInfo> GetServerRealAsync(int serverId, CancellationToken ct)
    {
        using var req = Request(HttpMethod.Get, $"/api/application/servers/{serverId}?include=allocations");
        using var resp = await http.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();
        return ParseServerInfo(await resp.Content.ReadAsStringAsync(ct));
    }

    private static PelicanServerInfo ParseServerInfo(string body)
    {
        // Pelican returns { attributes: { id, uuid, allocation, relationships: { allocations: { data: [...] } } } };
        // relationships are present only when requested with ?include=allocations.
        using var doc = JsonDocument.Parse(body);
        var attrs = doc.RootElement.GetProperty("attributes");

        int id = attrs.TryGetProperty("id", out var idp) ? idp.GetInt32() : 0;
        Guid uuid = Guid.TryParse(FindString(attrs, "uuid"), out var g) ? g : Guid.Empty;
        string status = FindString(attrs, "status") ?? "unknown";
        return new PelicanServerInfo { Id = id, Uuid = uuid, Address = DefaultAddress(attrs), Status = status };
    }

    private static string DefaultAddress(JsonElement server)
    {
        if (!server.TryGetProperty("allocation", out var defaultId)
            || !server.TryGetProperty("relationships", out var rel)
            || !rel.TryGetProperty("allocations", out var allocs)
            || !allocs.TryGetProperty("data", out var list))
            return "";
        foreach (var item in list.EnumerateArray())
        {
            var alloc = item.GetProperty("attributes");
            if (alloc.GetProperty("id").GetInt32() == defaultId.GetInt32())
                return $"{PublicIp(alloc)}:{alloc.GetProperty("port").GetInt32()}";
        }
        return "";
    }

    private async Task PostLifecycleAsync(string path, int serverId, CancellationToken ct)
    {
        if (_dryRun)
        {
            logger.LogWarning("[dry-run] lifecycle {Path} server {ServerId} (no-op)", path, serverId);
            return;
        }
        using var req = Request(HttpMethod.Post, $"/api/application/servers/{serverId}{path}");
        using var resp = await http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"Pelican lifecycle {path} failed: {(int)resp.StatusCode}");
    }

    private sealed record DryAllocation(int Id, string Ip, int Port, int? ServerId);

    private readonly List<DryAllocation> _dryAllocations = [];
    private readonly List<(int Id, string Address)> _dryServers = [];

    private List<DryAllocation> DryAllocations()
    {
        if (_dryAllocations.Count == 0)
        {
            for (var p = 25590; p < 25610; p++)
                _dryAllocations.Add(new DryAllocation(p, "0.0.0.0", p, null));
        }
        return _dryAllocations;
    }

    public Task ReinstallServerAsync(int serverId, CancellationToken ct = default) =>
        PostLifecycleAsync("/reinstall", serverId, ct);

    public async Task DeleteServerAsync(int serverId, CancellationToken ct = default)
    {
        if (_dryRun)
        {
            logger.LogWarning("[dry-run] DeleteServerAsync({ServerId}) (no-op)", serverId);
            return;
        }
        // The /force route deletes the panel's record even when the node's wings is unreachable (a PC that's off or
        // unpaired); a 404 means an earlier attempt already removed it.
        using var req = Request(HttpMethod.Delete, $"/api/application/servers/{serverId}/force");
        using var resp = await http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode && resp.StatusCode != System.Net.HttpStatusCode.NotFound)
            throw new HttpRequestException($"Pelican delete server failed: {(int)resp.StatusCode}");
    }
}