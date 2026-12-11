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

### Adding a port to an existing node

There's no helper for this. Append a rule to the node's forwards file and reload the firewall:

```sh
grep -h "udp dport 19132 " /etc/relay/forwards.d/*.nft   # must print nothing (port not taken)
echo 'add rule ip relay_nat prerouting iifname "ens3" udp dport 19132 dnat to 10.66.0.2' \
  >> /etc/relay/forwards.d/test-mc.nft                    # node's file and IP from `grep -A3 "node: test-mc" /etc/wireguard/wg0.conf`
nft -c -f /etc/relay/firewall.nft && systemctl reload relay-firewall
```

Check that the node still exists first (`grep "node: test-mc" /etc/wireguard/wg0.conf`). If it was removed, this
creates an orphan forwards file pointing at a dead address. Delete that file and use `relay-add-node` with all the ports.
`relay-remove-node` deletes the node's forwards file, including any ports added this way.

The node config routes all of its traffic through the relay (`AllowedIPs = 0.0.0.0/0`), so game servers see
players' real IPs. The node's private key is printed once and not stored on the relay.

## Wings proxy

The panel and players' browsers reach each node's wings API and console through Caddy on the relay:
`https://n<i>.<NODES_DOMAIN>` (TCP 443) is proxied to `10.66.0.<i>:8080` over the tunnel. One wildcard
certificate covers every node, issued through Cloudflare DNS, so no port 80 is needed.

1. In Cloudflare, add a **DNS-only** (grey cloud) `A` record `*.nodes` pointing at the relay. Cloudflare's own
   certificates don't cover two-level wildcards, so a proxied record breaks TLS.
2. Create an API token from the "Edit zone DNS" template, scoped to the zone, and save it on the relay without
   it showing on screen:
   ```sh
   install -d -m 700 /etc/caddy && read -rs CF && printf 'CLOUDFLARE_API_TOKEN=%s\n' "$CF" > /etc/caddy/cloudflare.env && unset CF
   ```
3. Run [`setup-proxy.sh`](setup-proxy.sh) as root:
   ```sh
   NODES_DOMAIN=nodes.example.com bash setup-proxy.sh
   ```

In Pelican, a node at `10.66.0.<i>` uses FQDN `n<i>.<NODES_DOMAIN>`, SSL, **Behind Proxy**, daemon port 443.
Wings itself listens on plain HTTP 8080 inside the tunnel. `n1` is the relay and always answers 404, and nodes
still can't reach the relay, so one node can't reach another's wings through the proxy.

SFTP (wings port 2022) isn't proxied. SSH has no hostname to route on, so it would need a relay port per node.

## Not done yet

- Hostname routing for Minecraft (mc-router) so every customer can share port 25565.
- Peers and forwards driven by the provisioner API instead of by hand.
- Egress limits for nodes, and DDoS protection (Bluehost has no game-grade filtering).
