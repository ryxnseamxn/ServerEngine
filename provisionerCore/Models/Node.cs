namespace ProvisionerCore.Models;

public class Node
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Pool { get; set; } = "bare-metal";
    public int? PelicanNodeId { get; set; }
    public string State { get; set; } = "available";
    public int MemoryMB { get; set; }
    public int DiskMB { get; set; }
    public int CpuPercent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>The user whose PC this is (Zitadel sub). Null for operator nodes, which anyone can rent on.</summary>
    public string? OwnerSubject { get; set; }

    /// <summary>The paired node's relay link, set by pairing; null for nodes added by hand.</summary>
    public RelayLink? Relay { get; set; }

    /// <summary>SHA-256 of the token the PC's host service authenticates with.</summary>
    public string? AgentTokenHash { get; set; }

    /// <summary>When the heartbeat last reached this paired node's wings through the relay.</summary>
    public DateTime? LastSeenAt { get; set; }

    /// <summary>How long a paired node counts as online after the heartbeat last reached it (a few missed probes).</summary>
    public static readonly TimeSpan OnlineWindow = TimeSpan.FromSeconds(45);

    /// <summary>Operator nodes have no heartbeat and count as online.</summary>
    public bool IsOnline(DateTime now) => Relay is null || LastSeenAt > now - OnlineWindow;
}

/// <summary>Where a node sits on the relay: its tunnel address, its WireGuard key and its block of public ports.</summary>
public class RelayLink
{
    /// <summary>Last octet of the node's tunnel address (10.66.0.n); also names its wings host, n{n}.nodes.domain.</summary>
    public int TunnelOctet { get; set; }
    public string WireGuardPublicKey { get; set; } = "";
    public int PortStart { get; set; }
    public int PortCount { get; set; }
}
