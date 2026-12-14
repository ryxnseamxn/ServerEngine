using System.Net;
using System.Net.Http.Json;

namespace NodeHost.Pairing;

public record PairingStart(string DeviceCode, string UserCode, int ExpiresIn, int Interval);

/// <summary>What the API returns once the owner approves: everything needed to write the seed and run the VM.</summary>
public record NodeBundle(
    int NodeId, string AgentToken, string Hostname, int VmCpus, int VmMemoryMB, int DataDiskMB,
    string TunnelAddress, string RelayPublicKey, string RelayEndpoint, string WingsConfig);

public enum PollResult { Pending, Expired }

/// <summary>The device side of pairing against the OwnBase API (see docs/node-pairing.md).</summary>
public class PairingClient(HttpClient http)
{
    /// <summary>Offers this PC: its public key, and the CPUs, memory and free disk (on the data directory's drive) it has.</summary>
    public async Task<PairingStart> StartAsync(string publicKey, string dataDir, CancellationToken ct)
    {
        var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dataDir))!);
        var body = new
        {
            wireGuardPublicKey = publicKey,
            hostname = Environment.MachineName,
            cpus = Environment.ProcessorCount,
            memoryMB = (int)(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (1024 * 1024)),
            diskMB = (int)Math.Min(int.MaxValue, drive.AvailableFreeSpace / (1024 * 1024)),
        };
        using var resp = await http.PostAsJsonAsync("/api/node-pairing", body, ct);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<PairingStart>(ct))!;
    }

    /// <summary>The bundle once approved, otherwise whether to keep waiting or start over.</summary>
    public async Task<(NodeBundle? Bundle, PollResult Result)> PollAsync(string deviceCode, CancellationToken ct)
    {
        using var resp = await http.PostAsJsonAsync("/api/node-pairing/token", new { deviceCode }, ct);
        return resp.StatusCode switch
        {
            HttpStatusCode.OK => ((await resp.Content.ReadFromJsonAsync<NodeBundle>(ct))!, PollResult.Pending),
            HttpStatusCode.Accepted => (null, PollResult.Pending),
            HttpStatusCode.Gone or HttpStatusCode.NotFound => (null, PollResult.Expired),
            _ => throw new HttpRequestException($"pairing poll failed: {(int)resp.StatusCode}"),
        };
    }
}
