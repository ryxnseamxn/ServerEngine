using System.Text;
using System.Text.Json;
using NodeHost.Pairing;

namespace NodeHost.Vm;

/// <summary>
/// Writes the cloud-init NoCloud seed (user-data, meta-data) for a paired node: the tunnel to the relay and the wings
/// config. user-data is cloud-config written as JSON (JSON is YAML), with file contents base64 so nothing needs
/// escaping. See node/image/README.md for the same seed written by hand.
/// </summary>
public static class SeedWriter
{
    const string HostGateway = "10.0.2.2"; // QEMU user networking's host address

    public static void Write(string seedDir, NodeBundle bundle, string privateKey, string? devSshKey)
    {
        Directory.CreateDirectory(seedDir);
        var relay = System.Net.IPEndPoint.Parse(bundle.RelayEndpoint);
        var files = new[]
        {
            File("/etc/systemd/network/10-uplink.network.d/relay.conf",
                $"# Only the encrypted tunnel leaves through the host NAT.\n[Route]\nDestination={relay.Address}/32\nGateway={HostGateway}\n"),
            File("/etc/systemd/network/90-wg0.netdev",
                "[NetDev]\nName=wg0\nKind=wireguard\nMTUBytes=1380\n\n[WireGuard]\nPrivateKeyFile=/etc/systemd/network/wg0.key\n\n" +
                $"[WireGuardPeer]\nPublicKey={bundle.RelayPublicKey}\nEndpoint={bundle.RelayEndpoint}\nAllowedIPs=0.0.0.0/0\nPersistentKeepalive=25\n"),
            File("/etc/systemd/network/90-wg0.network",
                $"[Match]\nName=wg0\n\n[Network]\nAddress={bundle.TunnelAddress}\nDNS=1.1.1.1\nDomains=~.\n\n" +
                "[Route]\nDestination=0.0.0.0/1\n\n[Route]\nDestination=128.0.0.0/1\n"),
            File("/etc/systemd/network/wg0.key", privateKey + "\n", "root:systemd-network", "0640"),
            File("/etc/pelican/config.yml", bundle.WingsConfig, "root:root", "0600"),
        };

        var userData = new Dictionary<string, object>
        {
            ["hostname"] = bundle.Hostname,
            ["ssh_pwauth"] = false,
            ["write_files"] = files,
            ["runcmd"] = new[] { new[] { "systemctl", "restart", "systemd-networkd" }, new[] { "systemctl", "start", "wings" } },
        };
        if (devSshKey is not null)
            userData["users"] = new[] { new { name = "dev", groups = "sudo, docker", shell = "/bin/bash",
                sudo = "ALL=(ALL) NOPASSWD:ALL", lock_passwd = true, ssh_authorized_keys = new[] { devSshKey } } };

        System.IO.File.WriteAllText(Path.Combine(seedDir, "user-data"), "#cloud-config\n" + JsonSerializer.Serialize(userData));
        System.IO.File.WriteAllText(Path.Combine(seedDir, "meta-data"),
            $"instance-id: node-{bundle.NodeId}\nlocal-hostname: {bundle.Hostname}\n");
    }

    static object File(string path, string content, string owner = "root:root", string permissions = "0644") => new
    {
        path, owner, permissions, encoding = "b64", content = Convert.ToBase64String(Encoding.UTF8.GetBytes(content)),
    };
}
