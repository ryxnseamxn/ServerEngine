using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using NodeHost.Egress;

namespace NodeHost.Setup;

/// <summary>
/// Installs and removes the OwnBaseNode service. The installer runs these elevated (`install`, `uninstall`); they're
/// safe to run again, so an upgrade is just another install.
/// </summary>
public static class ServiceSetup
{
    public const string ServiceName = "OwnBaseNode";
    static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(60);

    public static void Install(NodeHostOptions o)
    {
        LockDataDir(o.DataDir);
        var binPath = $"\"{Environment.ProcessPath}\"";
        if (Exists()) Sc("config", ServiceName, "binPath=", binPath, "start=", "delayed-auto");
        else Sc("create", ServiceName, "binPath=", binPath, "start=", "delayed-auto", "DisplayName=", "OwnBase node");
        Sc("description", ServiceName, "Runs this PC's OwnBase game server VM.");
        Sc("failure", ServiceName, "reset=", "3600", "actions=", "restart/10000/restart/60000/restart/300000");
        Sc("failureflag", ServiceName, "1"); // a crash exits non-zero; count that as a failure, not a clean stop
        using var service = new ServiceController(ServiceName);
        if (service.Status != ServiceControllerStatus.Running) service.Start();
    }

    /// <summary>Stops the service before files are replaced (upgrade) or removed (uninstall).</summary>
    public static void Stop()
    {
        if (!Exists()) return;
        using var service = new ServiceController(ServiceName);
        if (service.Status == ServiceControllerStatus.Stopped) return;
        if (service.Status != ServiceControllerStatus.StopPending) service.Stop();
        service.WaitForStatus(ServiceControllerStatus.Stopped, StopTimeout);
    }

    /// <summary>Removes the service and the egress filters. The VM's disks stay unless deleteData is set.</summary>
    public static void Uninstall(NodeHostOptions o, bool deleteData)
    {
        Stop();
        if (Exists()) Sc("delete", ServiceName);
        EgressFilter.Remove();
        File.Delete(o.PairingLinkFile);
        if (deleteData && Directory.Exists(o.DataDir)) Directory.Delete(o.DataDir, recursive: true);
    }

    /// <summary>
    /// The data directory holds the agent token, the tunnel's private key and the wings token: SYSTEM and
    /// Administrators only, nothing inherited from ProgramData (where Users can read).
    /// </summary>
    static void LockDataDir(string dataDir)
    {
        var dir = Directory.CreateDirectory(dataDir);
        var acl = new DirectorySecurity();
        acl.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        foreach (var sid in new[] { WellKnownSidType.LocalSystemSid, WellKnownSidType.BuiltinAdministratorsSid })
            acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid, null), FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None,
                AccessControlType.Allow));
        dir.SetAccessControl(acl);
    }

    static bool Exists() => ServiceController.GetServices().Any(s => s.ServiceName == ServiceName);

    static void Sc(params string[] args)
    {
        var start = new ProcessStartInfo("sc.exe") { UseShellExecute = false, RedirectStandardOutput = true };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var sc = Process.Start(start)!;
        var output = sc.StandardOutput.ReadToEnd();
        sc.WaitForExit();
        if (sc.ExitCode != 0) throw new InvalidOperationException($"sc.exe {args[0]} failed ({sc.ExitCode}): {output.Trim()}");
    }
}
