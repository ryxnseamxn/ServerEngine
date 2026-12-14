using System.ServiceProcess;
using Microsoft.Extensions.Options;
using NodeHost.Egress;
using NodeHost.Pairing;
using NodeHost.Vm;

namespace NodeHost;

/// <summary>
/// Keeps the node VM running: pairs the PC if it isn't yet, installs the egress filters, then builds the seed ISO and
/// disk and runs QEMU, restarting it with backoff.
/// </summary>
public class VmSupervisor(IOptions<NodeHostOptions> options, Pairer pairer, IHostLifetime lifetime, ILogger<VmSupervisor> logger)
    : BackgroundService
{
    static readonly TimeSpan FirstRetry = TimeSpan.FromSeconds(5), MaxRetry = TimeSpan.FromMinutes(5);
    static readonly TimeSpan HealthyRun = TimeSpan.FromMinutes(10), ShutdownGrace = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await SuperviseAsync(stoppingToken);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Windows applies the service's restart actions to a stop that reports a non-zero exit code (with
            // `sc.exe failureflag OwnBaseNode 1`). The service reports ServiceBase.ExitCode, not the process's.
            logger.LogCritical(e, "the node host failed");
            Environment.ExitCode = 1;
            if (lifetime is ServiceBase service) service.ExitCode = 1;
            throw;
        }
    }

    async Task SuperviseAsync(CancellationToken stoppingToken)
    {
        var o = options.Value;
        Directory.CreateDirectory(o.DataDir);
        var node = PairedNode.Load(o.NodeFile) ?? await pairer.PairAsync(stoppingToken);
        EgressFilter.Install(o.QemuExe, node.Relay);
        logger.LogInformation("egress filters installed: {Qemu} may only reach {Relay}/udp", o.QemuExe, node.Relay);
        SeedIso.Build(o.SeedDir, o.SeedIso);
        VmDisks.EnsureOsDisk(o, logger);
        VmDisks.EnsureDataDisk(o, node);

        var retry = FirstRetry;
        while (!stoppingToken.IsCancellationRequested)
        {
            var ranFor = await RunOnceAsync(o, node, stoppingToken);
            if (stoppingToken.IsCancellationRequested) break;
            retry = ranFor >= HealthyRun ? FirstRetry : TimeSpan.FromTicks(Math.Min(retry.Ticks * 2, MaxRetry.Ticks));
            logger.LogWarning("restarting the VM in {Delay}", retry);
            await Task.Delay(retry, stoppingToken).ContinueWith(_ => { });
        }
    }

    async Task<TimeSpan> RunOnceAsync(NodeHostOptions o, PairedNode node, CancellationToken stoppingToken)
    {
        var started = DateTime.UtcNow;
        await using var vm = await QemuVm.StartAsync(o, node, stoppingToken);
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
