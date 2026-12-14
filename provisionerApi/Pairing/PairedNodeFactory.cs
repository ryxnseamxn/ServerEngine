using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProvisionerApi.Relay;
using ProvisionerCore.Data;
using ProvisionerCore.Models;
using ProvisionerCore.Pelican;

namespace ProvisionerApi.Pairing;

/// <summary>Turns an approved pairing into a node: a tunnel address, a block of relay ports and a Pelican node.</summary>
public class PairedNodeFactory(AppDbContext db, PelicanNodeClient pelican, IOptions<RelayOptions> relayOptions)
{
    const int FirstNodeOctet = 2, LastNodeOctet = 254;
    readonly RelayOptions _relay = relayOptions.Value;

    /// <summary>Creates the Pelican node and saves the Node; the relay agent picks up the peer and forwards.</summary>
    public async Task<Node> CreateAsync(NodePairing pairing, PairingApproveRequest req, string owner, CancellationToken ct)
    {
        var taken = await db.Nodes.AsNoTracking().Where(n => n.Relay != null).Select(n => n.Relay!).ToListAsync(ct);
        var link = new RelayLink
        {
            TunnelOctet = FreeOctet(taken.Select(l => l.TunnelOctet).ToHashSet()),
            WireGuardPublicKey = pairing.WireGuardPublicKey,
            PortStart = FreePortBlock(taken, req.PortCount),
            PortCount = req.PortCount,
        };
        var spec = new PelicanNodeSpec(req.Name, $"n{link.TunnelOctet}.{_relay.NodesDomain}", req.MemoryMB, req.DiskMB, req.Cpus * 100);

        int pelicanId = await pelican.CreateNodeAsync(spec, ct);
        try
        {
            await pelican.AddAllocationsAsync(pelicanId, _relay.PublicIp, link.PortStart, link.PortCount, ct);
            var node = new Node
            {
                Name = req.Name, Pool = "byo", PelicanNodeId = pelicanId, State = "available",
                MemoryMB = req.MemoryMB, DiskMB = req.DiskMB, CpuPercent = req.Cpus * 100,
                OwnerSubject = owner, Relay = link,
            };
            db.Nodes.Add(node);
            pairing.Node = node;
            await db.SaveChangesAsync(ct);
            return node;
        }
        catch
        {
            await pelican.DeleteNodeAsync(pelicanId, CancellationToken.None);
            throw;
        }
    }

    static int FreeOctet(HashSet<int> taken) =>
        Enumerable.Range(FirstNodeOctet, LastNodeOctet - FirstNodeOctet + 1).FirstOrDefault(o => !taken.Contains(o)) is var o and > 0
            ? o
            : throw new PairingException("The relay has no free tunnel addresses.");

    int FreePortBlock(List<RelayLink> taken, int count)
    {
        int start = _relay.PortRangeStart;
        foreach (var block in taken.OrderBy(l => l.PortStart))
        {
            if (start + count <= block.PortStart) break;
            start = Math.Max(start, block.PortStart + block.PortCount);
        }
        return start + count - 1 <= _relay.PortRangeEnd
            ? start
            : throw new PairingException("The relay has no free ports left.");
    }
}

public class PairingException(string message) : Exception(message);
