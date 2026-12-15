using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProvisionerCore.Data;

namespace ProvisionerApi.Relay;

/// <summary>
/// Probes every paired node's wings through the relay, the same way Pelican reaches it, and records when it last
/// answered (Node.LastSeenAt). A PC that's off, a stopped host service, a booting VM and a down tunnel all look the same
/// from here: no answer.
/// </summary>
public class NodeHeartbeat(
    IDbContextFactory<AppDbContext> dbFactory, IHttpClientFactory httpFactory, IOptions<RelayOptions> options,
    ILogger<NodeHeartbeat> logger) : BackgroundService
{
    static readonly TimeSpan Interval = TimeSpan.FromSeconds(15), ProbeTimeout = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await BeatAsync(stoppingToken);
            }
            catch (Exception e) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(e, "node heartbeat failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    async Task BeatAsync(CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var nodes = await db.Nodes.AsNoTracking().Where(n => n.Relay != null)
            .Select(n => new { n.Id, n.Relay!.TunnelOctet }).ToListAsync(ct);
        var probes = await Task.WhenAll(nodes.Select(async n =>
            (n.Id, Answered: await WingsAnswersAsync(options.Value.NodeHost(n.TunnelOctet), ct))));
        var seen = probes.Where(p => p.Answered).Select(p => p.Id).ToList();
        if (seen.Count == 0) return;
        var now = DateTime.UtcNow;
        await db.Nodes.Where(n => seen.Contains(n.Id)).ExecuteUpdateAsync(s => s.SetProperty(n => n.LastSeenAt, now), ct);
    }

    /// <summary>Wings answers /api/system with 401 to a caller without its token; the relay's proxy answers 502 when
    /// the node's tunnel or wings is down.</summary>
    async Task<bool> WingsAnswersAsync(string host, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(ProbeTimeout);
        try
        {
            using var resp = await httpFactory.CreateClient(nameof(NodeHeartbeat)).GetAsync($"https://{host}/api/system", timeout.Token);
            return resp.StatusCode == HttpStatusCode.Unauthorized || resp.IsSuccessStatusCode;
        }
        catch (Exception e) when (e is HttpRequestException || (e is OperationCanceledException && !ct.IsCancellationRequested))
        {
            return false;
        }
    }
}
