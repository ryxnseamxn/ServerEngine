using System.Net;

namespace NodeHost;

public class NodeHostOptions
{
    public const string Section = "NodeHost";

    /// <summary>Directory holding the bundled qemu-system-x86_64.exe and qemu-img.exe.</summary>
    public string QemuDir { get; set; } = @"C:\Program Files\OwnBase\qemu";

    /// <summary>The node image from node/image, never written to; the VM writes to an overlay in DataDir.</summary>
    public string BaseImage { get; set; } = @"C:\Program Files\OwnBase\ownbase-node.qcow2";

    /// <summary>Holds the overlay disk, the seed (seed\user-data, seed\meta-data), seed.iso and serial.log.</summary>
    public string DataDir { get; set; } = @"C:\ProgramData\OwnBase\node";

    /// <summary>The relay's WireGuard endpoint: the only place the VM may send packets.</summary>
    public string RelayEndpoint { get; set; } = "";

    public int MemoryMB { get; set; } = 8192;
    public int Cpus { get; set; } = 4;

    /// <summary>Development only: forwards 127.0.0.1:port to the VM's SSH.</summary>
    public int? DevSshPort { get; set; }

    public string QemuExe => Path.Combine(QemuDir, "qemu-system-x86_64.exe");
    public string QemuImgExe => Path.Combine(QemuDir, "qemu-img.exe");
    public string OverlayDisk => Path.Combine(DataDir, "disk.qcow2");
    public string SeedDir => Path.Combine(DataDir, "seed");
    public string SeedIso => Path.Combine(DataDir, "seed.iso");
    public string SerialLog => Path.Combine(DataDir, "serial.log");
    public IPEndPoint Relay => IPEndPoint.Parse(RelayEndpoint);
}
