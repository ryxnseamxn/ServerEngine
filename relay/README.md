# Relay

The public box that players connect to. It forwards game ports over WireGuard to customer nodes, so
nodes need no port forwarding and their home IPs stay hidden. Design: [`docs/byo-node.md`](../docs/byo-node.md).

Currently the Bluehost VPS: Ubuntu 24.04, KVM, public interface `ens3`.

## Install

As root on the VPS:

```sh
curl -fsSL <raw url of relay/setup.sh> | bash
```

It's safe to re-run. When the firewall goes live, the script waits 2 minutes for you to confirm, from a second
SSH session, that you can still log in. Otherwise it rolls the firewall back. It doesn't persist the rules until
you confirm, so a reboot from the Bluehost console also clears them.

What it sets up:

| Piece | Where |
|---|---|
| WireGuard `wg0`, `10.66.0.1/24`, UDP 51820 | `/etc/wireguard/wg0.conf`, `wg-quick@wg0` |
| Firewall: inbound SSH + WireGuard only, nodes isolated from each other and from the relay, NAT for node egress | `/etc/relay/firewall.nft`, `relay-firewall.service` |
| Game-port forwards, one file per node | `/etc/relay/forwards.d/<node>.nft` |
| fail2ban, unattended security upgrades | stock Ubuntu packages |
| Optional key-only SSH (asked only if root has an authorized key) | `/etc/ssh/sshd_config.d/00-relay-hardening.conf` |

## Nodes

```sh
relay-add-node test-mc tcp:25565               # prints the node's WireGuard config
relay-add-node test-valheim udp:2456-2458
relay-remove-node test-mc
```

The node config routes all of its traffic through the relay (`AllowedIPs = 0.0.0.0/0`), so game servers see
players' real IPs. The node's private key is printed once and not stored on the relay.

## Not done yet

- Hostname routing for Minecraft (mc-router) so every customer can share port 25565.
- Peers and forwards driven by the provisioner API instead of by hand.
- Egress limits for nodes, and DDoS protection (Bluehost has no game-grade filtering).
