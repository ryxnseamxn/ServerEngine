namespace ProvisionerApi.Relay;

/// <summary>The relay that paired nodes tunnel to (one for now; a table when there is a second).</summary>
public class RelayOptions
{
    public const string Section = "Relay";

    public string PublicIp { get; set; } = "";
    public int WireGuardPort { get; set; } = 51820;
    public string WireGuardPublicKey { get; set; } = "";
    /// <summary>First three octets of the tunnel /24; the relay is .1 and nodes get .2 to .254.</summary>
    public string TunnelPrefix { get; set; } = "10.66.0";
    /// <summary>The relay's Caddy proxies n{octet}.{NodesDomain} to that node's wings.</summary>
    public string NodesDomain { get; set; } = "";
    /// <summary>Public ports handed out to nodes in blocks, forwarded for both TCP and UDP.</summary>
    public int PortRangeStart { get; set; } = 30000;
    public int PortRangeEnd { get; set; } = 39999;
    /// <summary>Bearer token the relay agent uses to read its desired state.</summary>
    public string AgentToken { get; set; } = "";

    public string Endpoint => $"{PublicIp}:{WireGuardPort}";
    public string TunnelAddress(int octet) => $"{TunnelPrefix}.{octet}";
    public string NodeHost(int octet) => $"n{octet}.{NodesDomain}";
}
