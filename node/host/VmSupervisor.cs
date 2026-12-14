using Microsoft.Extensions.Options;
using NodeHost.Egress;
using NodeHost.Vm;

namespace NodeHost;

/// <summary>Keeps the node VM running: egress filters first, then the seed and disk, then QEMU, restarted with backoff.</summary>
public class VmSupervisor(IOptions<NodeHostOptions> options, ILogger<VmSupervisor> logger) : BackgroundService
{
    static readonly TimeSpan FirstRetry = TimeSpan.FromSeconds(5), MaxRetry = TimeSpan.FromMinutes(5);
    static readonly TimeSpan HealthyRun = TimeSpan.FromMinutes(10), ShutdownGrace = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var o = options.Value;
        Directory.CreateDirectory(o.DataDir);
        EgressFilter.Install(o.QemuExe, o.Relay);
        logger.LogInformation("egress filters installed: {Qemu} may only reach {Relay}/udp", o.QemuExe, o.Relay);
        SeedIso.Build(o.SeedDir, o.SeedIso);
        QemuVm.EnsureOverlay(o);

        var retry = FirstRetry;
        while (!stoppingToken.IsCancellationRequested)
        {
            var ranFor = await RunOnceAsync(o, stoppingToken);
            if (stoppingToken.IsCancellationRequested) break;
            retry = ranFor >= HealthyRun ? FirstRetry : TimeSpan.FromTicks(Math.Min(retry.Ticks * 2, MaxRetry.Ticks));
            logger.LogWarning("restarting the VM in {Delay}", retry);
            await Task.Delay(retry, stoppingToken).ContinueWith(_ => { });
        }
    }

    async Task<TimeSpan> RunOnceAsync(NodeHostOptions o, CancellationToken stoppingToken)
    {
        var started = DateTime.UtcNow;
        await using var vm = await QemuVm.StartAsync(o, stoppingToken);
        logger.LogInformation("VM started");
        var stderr = vm.StandardErrorAsync(CancellationToken.None);
        try
        {
            await vm.WaitForExitAsync(stoppingToken);
            logger.LogError("VM exited with code {Code}: {Stderr}", vm.ExitCode, (await stderr).Trim());
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("stopping: shutting the VM down");
            await vm.ShutDownAsync(ShutdownGrace);
        }
        return DateTime.UtcNow - started;
    }
}
