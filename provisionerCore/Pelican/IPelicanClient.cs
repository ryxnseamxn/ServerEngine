namespace ProvisionerCore.Pelican;

public interface IPelicanClient
{
    bool DryRun { get; }
    Task<IReadOnlyList<PelicanAllocation>> ListFreeAllocationsAsync(int nodeId, CancellationToken ct = default);
    Task<PelicanServerInfo> CreateServerAsync(PelicanCreateServerRequest request, CancellationToken ct = default);
    Task<PelicanServerInfo> GetServerAsync(int serverId, CancellationToken ct = default);
    Task SuspendServerAsync(int serverId, CancellationToken ct = default);
    Task UnsuspendServerAsync(int serverId, CancellationToken ct = default);
    Task ReinstallServerAsync(int serverId, CancellationToken ct = default);
    Task DeleteServerAsync(int serverId, CancellationToken ct = default);
}