using Microsoft.EntityFrameworkCore;
using ProvisionerCore.Data;
using ProvisionerCore.Models;
using ProvisionerCore.Pelican;

namespace ProvisionerApi.Provisioning;

/// <summary>
/// Drains the RentalJobs table one job at a time. The claimed row stays locked
/// for the whole run, so a crash rolls the claim back and the job is retried.
/// A provision whose node can't be reached waits for it (NotBefore) for a few minutes before failing.
/// </summary>
public class JobProcessor(
    IDbContextFactory<AppDbContext> dbFactory, RentalProcessor processor, JobSignal signal,
    ILogger<JobProcessor> logger)
    : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan NodeRetryDelay = TimeSpan.FromSeconds(15), NodeWaitLimit = TimeSpan.FromMinutes(5);
    private const string NodeOfflineError =
        "The PC hosting this server stayed offline. Turn it on, make sure OwnBase is running, then delete this server and rent it again.";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (await TryRunNextJobAsync(stoppingToken)) continue;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "job loop failed; retrying after poll interval");
            }
            await signal.WaitAsync(PollInterval, stoppingToken);
        }
    }

    private async Task<bool> TryRunNextJobAsync(CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var job = (await db.RentalJobs
            .FromSql($"""
                SELECT * FROM "RentalJobs"
                WHERE "CompletedAt" IS NULL AND ("NotBefore" IS NULL OR "NotBefore" <= {DateTime.UtcNow})
                ORDER BY "Id"
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(ct)).SingleOrDefault();
        if (job is null) return false;

        if (await RunAsync(job, ct)) job.CompletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    /// <summary>Runs the job; false when it's put off until its node is reachable.</summary>
    private async Task<bool> RunAsync(RentalJob job, CancellationToken ct)
    {
        try
        {
            if (job.Action == RentalAction.Provision)
                await processor.ProvisionAsync(job.RentalId, ct);
            else
                await processor.ApplyControlAsync(job.RentalId, job.Action, ct);
        }
        catch (NodeUnreachableException) when (job.Action == RentalAction.Provision && DateTime.UtcNow - job.CreatedAt < NodeWaitLimit)
        {
            logger.LogWarning("rental {RentalId}: its node is unreachable; retrying in {Delay}", job.RentalId, NodeRetryDelay);
            job.NotBefore = DateTime.UtcNow + NodeRetryDelay;
            return false;
        }
        catch (NodeUnreachableException) when (job.Action == RentalAction.Provision)
        {
            logger.LogError("rental {RentalId}: its node stayed unreachable for {Limit}", job.RentalId, NodeWaitLimit);
            await processor.MarkErrorAsync(job.RentalId, NodeOfflineError, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "rental {RentalId} {Action} failed", job.RentalId, job.Action);
            await processor.MarkErrorAsync(job.RentalId, $"{job.Action} failed: {ex.Message}", ct);
        }
        return true;
    }
}
