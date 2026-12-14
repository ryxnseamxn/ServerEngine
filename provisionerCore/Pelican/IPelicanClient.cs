namespace ProvisionerCore.Pelican;

public interface IPelicanClient
{
    bool DryRun { get; }
    Task<IReadOnlyList<PelicanAllocation>> ListFreeAllocationsAsync(int nodeId, CancellationToken ct = default);
    /// <summary>The egg's default startup command, used when a template doesn't set its own.</summary>
    Task<string> GetEggStartupAsync(int eggId, CancellationToken ct = default);
    Task<PelicanServerInfo> CreateServerAsync(PelicanCreateServerRequest request, CancellationToken ct = default);
    Task<PelicanServerInfo> GetServerAsync(int serverId, CancellationToken ct = default);
    Task ReinstallServerAsync(int serverId, CancellationToken ct = default);
    Task DeleteServerAsync(int serverId, CancellationToken ct = default);
}