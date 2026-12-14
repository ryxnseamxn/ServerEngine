using DiscUtils.Iso9660;

namespace NodeHost.Vm;

/// <summary>Packs the per-node cloud-init seed (user-data, meta-data) into the NoCloud ISO the VM boots with.</summary>
public static class SeedIso
{
    static readonly string[] Files = ["user-data", "meta-data"];

    public static void Build(string seedDir, string isoPath)
    {
        var builder = new CDBuilder { UseJoliet = true, VolumeIdentifier = "cidata" };
        foreach (var name in Files)
        {
            var path = Path.Combine(seedDir, name);
            if (!File.Exists(path)) throw new FileNotFoundException($"the node seed is missing {name}", path);
            builder.AddFile(name, File.ReadAllBytes(path));
        }
        builder.Build(isoPath);
    }
}
