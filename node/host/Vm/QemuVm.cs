using System.Diagnostics;
using NodeHost.Pairing;

namespace NodeHost.Vm;

/// <summary>One run of the node VM: a QEMU process with WHPX, the OS and data disks, the seed and user-mode networking.</summary>
public sealed class QemuVm : IAsyncDisposable
{
    const string QmpPipe = "ownbase-node-qmp";
    const string DataDiskSerial = "ownbase-data"; // the guest mounts /dev/disk/by-id/virtio-ownbase-data (node/image)
    static readonly TimeSpan QmpConnectTimeout = TimeSpan.FromSeconds(30), QemuExitWait = TimeSpan.FromSeconds(2);

    readonly Process _process;
    readonly KillOnCloseJob _job;
    readonly QmpSession _qmp;

    QemuVm(Process process, KillOnCloseJob job, QmpSession qmp)
    {
        _process = process;
        _job = job;
        _qmp = qmp;
    }

    public static async Task<QemuVm> StartAsync(NodeHostOptions o, PairedNode node, CancellationToken ct)
    {
        var process = Process.Start(StartInfo(o, node))!;
        var job = new KillOnCloseJob();
        job.Add(process);
        try
        {
            return new QemuVm(process, job, await QmpSession.ConnectAsync(QmpPipe, QmpConnectTimeout, ct));
        }
        catch (Exception e)
        {
            // QEMU parses most of its arguments only once the pipe is connected, so a bad one shows up here.
            var exited = e is not OperationCanceledException && process.WaitForExit(QemuExitWait);
            job.Dispose(); // kills QEMU
            using (process)
                if (exited) throw new InvalidOperationException($"QEMU exited with code {process.ExitCode}: {process.StandardError.ReadToEnd().Trim()}", e);
            throw;
        }
    }

    static ProcessStartInfo StartInfo(NodeHostOptions o, PairedNode node)
    {
        var netdev = "user,id=n0" + (o.DevSshPort is { } port ? $",hostfwd=tcp:127.0.0.1:{port}-:22" : "");
        var start = new ProcessStartInfo(o.QemuExe)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
        };
        foreach (var arg in new[]
        {
            "-name", "ownbase-node", "-accel", "whpx", "-machine", "q35",
            "-smp", node.VmCpus.ToString(), "-m", node.VmMemoryMB.ToString(),
            // QEMU 9+ takes a disk's serial on the device, not on -drive. With the disks as devices the firmware
            // no longer picks the OS disk on its own, so it gets bootindex 0.
            "-drive", $"file={o.OsDisk},if=none,id=os",
            "-device", "virtio-blk-pci,drive=os,bootindex=0",
            "-drive", $"file={o.DataDisk},if=none,id=data",
            "-device", $"virtio-blk-pci,drive=data,serial={DataDiskSerial}",
            "-drive", $"file={o.SeedIso},media=cdrom,readonly=on",
            "-netdev", netdev, "-device", "virtio-net-pci,netdev=n0",
            "-display", "none", "-serial", $"file:{o.SerialLog}",
            "-qmp", $"pipe:{QmpPipe}",
        }) start.ArgumentList.Add(arg);
        return start;
    }

    public int ExitCode => _process.ExitCode;
    public Task<string> StandardErrorAsync(CancellationToken ct) => _process.StandardError.ReadToEndAsync(ct);
    public Task WaitForExitAsync(CancellationToken ct) => _process.WaitForExitAsync(ct);

    /// <summary>Asks the guest to shut down (ACPI power button) and kills QEMU if it hasn't exited in time.</summary>
    public async Task ShutDownAsync(TimeSpan timeout)
    {
        using var cts = new CancellationTokenSource(timeout);
        try
        {
            await _qmp.PowerDownAsync(cts.Token);
            await _process.WaitForExitAsync(cts.Token);
        }
        catch (Exception e) when (e is OperationCanceledException or IOException)
        {
            if (!_process.HasExited) _process.Kill();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _qmp.DisposeAsync();
        _job.Dispose();
        _process.Dispose();
    }
}
