using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NodeHost.Pairing;

/// <summary>This PC's node identity after pairing, kept in the data directory (readable by SYSTEM and Administrators only).</summary>
public record PairedNode(int NodeId, string AgentToken, string RelayEndpoint, int VmCpus, int VmMemoryMB, int DataDiskMB)
{
    [JsonIgnore] public IPEndPoint Relay => IPEndPoint.Parse(RelayEndpoint);

    public static PairedNode? Load(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<PairedNode>(File.ReadAllText(path)) : null;

    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this));
}
