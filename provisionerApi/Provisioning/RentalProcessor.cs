using Microsoft.EntityFrameworkCore;
using ProvisionerCore.Data;
using ProvisionerCore.Models;
using ProvisionerCore.Pelican;
using System.Text.Json;

namespace ProvisionerApi.Provisioning;

/// <summary>Applies provisioning/lifecycle to a rental against the Pelican panel.</summary>
public class RentalProcessor(
    IDbContextFactory<AppDbContext> dbFactory, IPelicanClient pelican, PelicanPowerClient power,
    PelicanOptions options, ILogger<RentalProcessor> logger)
{
    public async Task ProvisionAsync(int rentalId, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var rental = await db.Rentals
            .Include(r => r.Template)
            .Include(r => r.Node)
            .FirstOrDefaultAsync(r => r.Id == rentalId, ct)
            ?? throw new InvalidOperationException($"rental {rentalId} not found");

        // Idempotent re-entry: already provisioned -> just reconcile.
        if (rental.PelicanServerId is not null)
        {
            logger.LogInformation("rental {RentalId} already provisioned as pelican server {ServerId}; reconciling",
                rental.Id, rental.PelicanServerId);
            rental.Status = RentalStatus.Running;
            await ReconcileRentalAsync(db, rental, ct);
            return;
        }

        if (!rental.Node.IsOnline(DateTime.UtcNow)) throw new NodeUnreachableException();

        var nodeId = rental.Node.PelicanNodeId
            ?? throw new InvalidOperationException(
                $"node '{rental.Node.Name}' has no PelicanNodeId; set it in the panel");

        rental.Status = RentalStatus.Provisioning;
        rental.Error = null;
        await db.SaveChangesAsync(ct);

        var allocations = await pelican.ListFreeAllocationsAsync(nodeId, ct);
        var allocation = allocations.FirstOrDefault()
            ?? throw new InvalidOperationException($"no free allocations on pelican node {nodeId}");
        logger.LogInformation("rental {RentalId}: picked allocation {AllocationId} ({Ip}:{Port})",
            rental.Id, allocation.Id, allocation.Ip, allocation.Port);

        var ownerId = options.OwnerUserId ?? 0;
        if (ownerId == 0 && !pelican.DryRun)
            throw new InvalidOperationException(
                "Pelican owner user id is not configured (Pelican:OwnerUserId); create a panel service user and set it in .env");

        var request = BuildCreateRequest(rental, allocation, ownerId, await StartupAsync(rental, ct));
        var created = await pelican.CreateServerAsync(request, ct);

        rental.PelicanServerId = created.Id;
        rental.Address = string.IsNullOrEmpty(created.Address) ? $"{allocation.Ip}:{allocation.Port}" : created.Address;
        rental.Status = RentalStatus.Running;
        await db.SaveChangesAsync(ct);
        logger.LogInformation("rental {RentalId} running at {Address} (pelican {ServerId})",
            rental.Id, rental.Address, created.Id);
    }

    public async Task ApplyControlAsync(int rentalId, RentalAction action, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var rental = await db.Rentals.FirstOrDefaultAsync(r => r.Id == rentalId, ct)
            ?? throw new InvalidOperationException($"rental {rentalId} not found");

        if (rental.PelicanServerId is not { } serverId)
        {
            if (action != RentalAction.Delete)
                throw new InvalidOperationException($"rental {rentalId} has no pelican server to control");
            // Provisioning failed before Pelican created a server, so only our record needs deleting.
            MarkDeleted(rental);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("rental {RentalId} deleted (it never had a pelican server)", rental.Id);
            return;
        }

        switch (action)
        {
            case RentalAction.Start:
                await SendPowerAsync(serverId, PowerSignal.Start, ct);
                rental.Status = RentalStatus.Running;
                break;
            case RentalAction.Stop:
                await SendPowerAsync(serverId, PowerSignal.Stop, ct);
                rental.Status = RentalStatus.Stopped;
                break;
            case RentalAction.Restart:
                await SendPowerAsync(serverId, PowerSignal.Restart, ct);
                rental.Status = RentalStatus.Running;
                break;
            case RentalAction.Reinstall:
                await pelican.ReinstallServerAsync(serverId, ct);
                rental.Status = RentalStatus.Running;
                break;
            case RentalAction.Delete:
                rental.Status = RentalStatus.Deleting;
                await db.SaveChangesAsync(ct);
                await pelican.DeleteServerAsync(serverId, ct);
                MarkDeleted(rental);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, null);
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("rental {RentalId} {Action} -> {Status}", rental.Id, action, rental.Status);
    }

    private async Task SendPowerAsync(int serverId, PowerSignal signal, CancellationToken ct)
    {
        var server = await pelican.GetServerAsync(serverId, ct);
        await power.SendAsync(server.Uuid, signal, ct);
    }

    private static void MarkDeleted(Rental rental)
    {
        rental.Status = RentalStatus.Deleted;
        rental.Address = null;
    }

    public async Task MarkErrorAsync(int rentalId, string error, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var rental = await db.Rentals.FirstOrDefaultAsync(r => r.Id == rentalId, ct);
        if (rental is null) return;
        rental.Status = RentalStatus.Error;
        rental.Error = error[..Math.Min(error.Length, 1024)];
        await db.SaveChangesAsync(ct);
    }

    private async Task ReconcileRentalAsync(AppDbContext db, Rental rental, CancellationToken ct)
    {
        if (rental.PelicanServerId is not { } serverId) return;
        try
        {
            var info = await pelican.GetServerAsync(serverId, ct);
            if (!string.IsNullOrEmpty(info.Address))
                rental.Address = info.Address;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "rental {RentalId}: reconcile of pelican server {ServerId} failed", rental.Id, serverId);
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>The template's startup command, with the EULA flag when the renter accepted the EULA.</summary>
    private async Task<string?> StartupAsync(Rental rental, CancellationToken ct)
    {
        var template = rental.Template;
        if (rental.EulaAcceptedAt is null) return template.Startup;
        var startup = string.IsNullOrWhiteSpace(template.Startup)
            ? await pelican.GetEggStartupAsync(template.PelicanEggId, ct)
            : template.Startup;
        return EulaStartup.Agree(startup);
    }

    private static PelicanCreateServerRequest BuildCreateRequest(
        Rental rental, PelicanAllocation allocation, int ownerId, string? startup)
    {
        var template = rental.Template;
        var env = string.IsNullOrWhiteSpace(template.EnvVarsJson)
            ? new Dictionary<string, object?>()
            : JsonSerializer.Deserialize<Dictionary<string, object?>>(template.EnvVarsJson)
              ?? new Dictionary<string, object?>();

        return new PelicanCreateServerRequest
        {
            Name = $"{template.Name} - {rental.Tenant}",
            User = ownerId,
            Egg = template.PelicanEggId,
            DockerImage = template.DockerImage,
            Startup = startup,
            Environment = env,
            Limits = new LimitsDto
            {
                Memory = template.MemoryMB,
                Disk = template.DiskMB,
                Cpu = template.CpuPercent,
            },
            FeatureLimits = new FeatureLimitsDto(),
            Allocation = new AllocationDto { Default = allocation.Id },
            StartOnCompletion = true,
        };
    }
}