using Microsoft.EntityFrameworkCore;
using ProvisionerCore.Data;
using ProvisionerCore.Models;

namespace ProvisionerApi.Provisioning;

/// <summary>
/// Drains the RentalJobs table one job at a time. The claimed row stays locked
/// for the whole run, so a crash rolls the claim back and the job is retried.
/// </summary>
public class JobProcessor(
    IDbContextFactory<AppDbContext> dbFactory, RentalProcessor processor, JobSignal signal,
    ILogger<JobProcessor> logger)
    : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);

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
                WHERE "CompletedAt" IS NULL
                ORDER BY "Id"
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(ct)).SingleOrDefault();
        if (job is null) return false;

        await RunAsync(job, ct);

        job.CompletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    private async Task RunAsync(RentalJob job, CancellationToken ct)
    {
        try
        {
            if (job.Action == RentalAction.Provision)
                await processor.ProvisionAsync(job.RentalId, ct);
            else
                await processor.ApplyControlAsync(job.RentalId, job.Action, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "rental {RentalId} {Action} failed", job.RentalId, job.Action);
            await processor.MarkErrorAsync(job.RentalId, $"{job.Action} failed: {ex.Message}", ct);
        }
    }
}
