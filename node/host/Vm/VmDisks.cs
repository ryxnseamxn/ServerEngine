using System.Diagnostics;
using System.Text.Json;
using NodeHost.Pairing;

namespace NodeHost.Vm;

/// <summary>
/// The VM's two disks. The OS disk is a throwaway overlay on the read-only base image, rebuilt whenever the base image
/// changes (a new image version). The data disk holds the game servers' files and is never rebuilt.
/// </summary>
public static class VmDisks
{
    public static void EnsureOsDisk(NodeHostOptions o, ILogger logger)
    {
        if (File.Exists(o.OsDisk) && BackingFile(o) == Path.GetFullPath(o.BaseImage)) return;
        if (File.Exists(o.OsDisk))
        {
            logger.LogWarning("the base image changed to {Image}; rebuilding the OS disk (game data is on the data disk)", o.BaseImage);
            File.Delete(o.OsDisk);
        }
        QemuImg(o, "create", "-q", "-f", "qcow2", "-F", "qcow2", "-b", Path.GetFullPath(o.BaseImage), o.OsDisk);
    }

    /// <summary>Creates the data disk on first start. qcow2 is sparse, so it only takes host space as servers use it.</summary>
    public static void EnsureDataDisk(NodeHostOptions o, PairedNode node)
    {
        if (File.Exists(o.DataDisk)) return;
        QemuImg(o, "create", "-q", "-f", "qcow2", o.DataDisk, $"{node.DataDiskMB}M");
    }

    static string? BackingFile(NodeHostOptions o)
    {
        using var info = JsonDocument.Parse(QemuImg(o, "info", "--output=json", o.OsDisk));
        return info.RootElement.TryGetProperty("full-backing-filename", out var backing)
            ? Path.GetFullPath(backing.GetString()!)
            : null;
    }

    static string QemuImg(NodeHostOptions o, params string[] args)
    {
        var start = new ProcessStartInfo(o.QemuImgExe) { UseShellExecute = false, RedirectStandardOutput = true };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException($"qemu-img {args[0]} exited with {process.ExitCode}");
        return output;
    }
}
