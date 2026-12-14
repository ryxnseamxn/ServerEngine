namespace ProvisionerApi.Pairing;

/// <summary>Sent by the host service to start pairing: the PC's WireGuard public key and what it has to share.</summary>
public record PairingStartRequest(string WireGuardPublicKey, string Hostname, int Cpus, int MemoryMB, int DiskMB);

/// <summary>The device code is the host service's secret; the owner approves with the user code at /pair?code=.</summary>
public record PairingStartResponse(string DeviceCode, string UserCode, int ExpiresIn, int Interval);

public record PairingTokenRequest(string DeviceCode);

/// <summary>Shown on the approval page so the owner can recognize their PC.</summary>
public record PairingDetails(string UserCode, string Hostname, int Cpus, int MemoryMB, int DiskMB, DateTime ExpiresAt, bool Approved);

/// <summary>What the owner shares with OwnBase from this PC.</summary>
public record PairingApproveRequest(string Name, int Cpus, int MemoryMB, int DiskMB, int PortCount);

/// <summary>Everything the host service needs to write the seed and run the VM. Returned once.</summary>
public record NodeBundle(
    int NodeId, string AgentToken, string Hostname, int VmCpus, int VmMemoryMB, int DataDiskMB,
    string TunnelAddress, string RelayPublicKey, string RelayEndpoint, string WingsConfig);
