using Microsoft.Extensions.Options;
using NodeHost.Vm;

namespace NodeHost.Pairing;

/// <summary>
/// Pairs this PC once: generates its WireGuard key, offers it to the API, waits for the owner to approve it at
/// /pair?code=..., then writes the seed and saves the node identity. Codes that expire are replaced with new ones.
/// </summary>
public class Pairer(PairingClient api, IOptions<NodeHostOptions> options, ILogger<Pairer> logger)
{
    static readonly TimeSpan RetryAfterError = TimeSpan.FromSeconds(30);

    public async Task<PairedNode> PairAsync(CancellationToken ct)
    {
        var o = options.Value;
        var (privateKey, publicKey) = WireGuardKeys.Generate();
        while (true)
        {
            try
            {
                var bundle = await WaitForApprovalAsync(publicKey, ct);
                if (bundle is null) continue; // expired: offer again with a new code
                SeedWriter.Write(o.SeedDir, bundle, privateKey, o.DevSshKey);
                var node = new PairedNode(bundle.NodeId, bundle.AgentToken, bundle.RelayEndpoint, bundle.VmCpus, bundle.VmMemoryMB);
                node.Save(o.NodeFile);
                File.Delete(o.PairingCodeFile);
                logger.LogWarning("paired as node {NodeId}", node.NodeId);
                return node;
            }
            catch (HttpRequestException e)
            {
                logger.LogWarning("pairing: can't reach {Api} ({Error}); retrying", o.ApiUrl, e.Message);
                await Task.Delay(RetryAfterError, ct);
            }
        }
    }

    async Task<NodeBundle?> WaitForApprovalAsync(string publicKey, CancellationToken ct)
    {
        var o = options.Value;
        var start = await api.StartAsync(publicKey, o.DataDir, ct);
        var url = $"{o.ApiUrl.TrimEnd('/')}/pair?code={start.UserCode}";
        // Warning level so it reaches the event log; the tray app will read the file and open the browser.
        logger.LogWarning("approve this PC at {Url} (code {UserCode})", url, start.UserCode);
        await File.WriteAllTextAsync(o.PairingCodeFile, $"{start.UserCode}\n{url}\n", ct);

        while (true)
        {
            await Task.Delay(TimeSpan.FromSeconds(start.Interval), ct);
            var (bundle, result) = await api.PollAsync(start.DeviceCode, ct);
            if (bundle is not null) return bundle;
            if (result == PollResult.Expired) return null;
        }
    }
}
