using System.Management;

namespace NodeHost.Setup;

/// <summary>What this PC needs before it can run the node VM. The value is the `check` command's exit code.</summary>
public enum Readiness
{
    Ready = 0,
    /// <summary>The Windows Hypervisor Platform feature is off; enable it, then restart.</summary>
    NeedsHypervisorPlatform = 10,
    /// <summary>Virtualization (Intel VT-x / AMD-V) is turned off in the BIOS/UEFI settings.</summary>
    VirtualizationOff = 11,
    /// <summary>Windows is older than Windows 10 2004.</summary>
    WindowsTooOld = 12,
    /// <summary>The feature is enabled but Windows hasn't restarted since.</summary>
    NeedsRestart = 13,
}

public static class Prerequisites
{
    const int MinWindowsBuild = 19041;
    const uint FeatureEnabled = 1;

    public static Readiness Check()
    {
        if (Environment.OSVersion.Version.Build < MinWindowsBuild) return Readiness.WindowsTooOld;

        // While the Windows hypervisor runs, the CPU reports its virtualization extensions as off (it owns them),
        // so the firmware setting only says something when no hypervisor is running.
        var hypervisorRunning = (bool)Single("SELECT HypervisorPresent FROM Win32_ComputerSystem")["HypervisorPresent"];
        var firmwareEnabled = (bool)Single("SELECT VirtualizationFirmwareEnabled FROM Win32_Processor")["VirtualizationFirmwareEnabled"];
        var platformEnabled = (uint)Single("SELECT InstallState FROM Win32_OptionalFeature WHERE Name = 'HypervisorPlatform'")["InstallState"] == FeatureEnabled;

        if (!hypervisorRunning && !firmwareEnabled) return Readiness.VirtualizationOff;
        if (!platformEnabled) return Readiness.NeedsHypervisorPlatform;
        return hypervisorRunning ? Readiness.Ready : Readiness.NeedsRestart;
    }

    public static string Describe(Readiness readiness) => readiness switch
    {
        Readiness.Ready => "This PC is ready to host.",
        Readiness.NeedsHypervisorPlatform => "Windows Hypervisor Platform needs to be turned on, then Windows restarted.",
        Readiness.VirtualizationOff =>
            "Virtualization is turned off in this PC's BIOS/UEFI settings. Turn on Intel VT-x or AMD-V (sometimes " +
            "called SVM Mode), then run setup again.",
        Readiness.WindowsTooOld => "OwnBase needs Windows 10 version 2004 or later, or Windows 11.",
        Readiness.NeedsRestart => "Restart Windows to finish turning on Windows Hypervisor Platform.",
        _ => readiness.ToString(),
    };

    static ManagementBaseObject Single(string query)
    {
        using var searcher = new ManagementObjectSearcher(query);
        return searcher.Get().Cast<ManagementBaseObject>().First();
    }
}
