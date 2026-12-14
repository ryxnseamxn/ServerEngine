namespace NodeHost;

public class NodeHostOptions
{
    public const string Section = "NodeHost";

    /// <summary>Directory holding the bundled qemu-system-x86_64.exe and qemu-img.exe.</summary>
    public string QemuDir { get; set; } = @"C:\Program Files\OwnBase\qemu";

    /// <summary>The node image from node/image, never written to; the VM writes to an overlay in DataDir.</summary>
    public string BaseImage { get; set; } = @"C:\Program Files\OwnBase\ownbase-node.qcow2";

    /// <summary>Holds node.json, the seed (seed\user-data, seed\meta-data), seed.iso, the overlay disk and serial.log.</summary>
    public string DataDir { get; set; } = @"C:\ProgramData\OwnBase\node";

    /// <summary>The OwnBase app; pairing runs against it and the owner approves this PC there.</summary>
    public string ApiUrl { get; set; } = "";

    /// <summary>Development only: forwards 127.0.0.1:port to the VM's SSH.</summary>
    public int? DevSshPort { get; set; }

    /// <summary>Development only: an SSH public key for a "dev" user in the VM.</summary>
    public string? DevSshKey { get; set; }

    public string QemuExe => Path.Combine(QemuDir, "qemu-system-x86_64.exe");
    public string QemuImgExe => Path.Combine(QemuDir, "qemu-img.exe");
    public string OverlayDisk => Path.Combine(DataDir, "disk.qcow2");
    public string SeedDir => Path.Combine(DataDir, "seed");
    public string SeedIso => Path.Combine(DataDir, "seed.iso");
    public string SerialLog => Path.Combine(DataDir, "serial.log");
    public string NodeFile => Path.Combine(DataDir, "node.json");
    public string PairingCodeFile => Path.Combine(DataDir, "pairing-code.txt");
}
