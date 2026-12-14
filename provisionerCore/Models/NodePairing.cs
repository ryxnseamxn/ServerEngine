namespace ProvisionerCore.Models;

/// <summary>
/// A PC waiting to become a node (device-code flow). The host service starts it and polls with the device code;
/// the owner approves it in the browser by its user code. Deleted once the host service has collected its config.
/// </summary>
public class NodePairing
{
    public int Id { get; set; }
    public string DeviceCodeHash { get; set; } = "";
    public string UserCode { get; set; } = "";
    public string WireGuardPublicKey { get; set; } = "";
    public string Hostname { get; set; } = "";
    public int Cpus { get; set; }
    public int MemoryMB { get; set; }
    public int DiskMB { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public int? NodeId { get; set; }
    public Node? Node { get; set; }
}
