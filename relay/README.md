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
| Game-port forwards, written by `relay-agent` | `/etc/relay/forwards.d/50-agent.nft` |
| fail2ban, unattended security upgrades | stock Ubuntu packages |
| Optional key-only SSH (asked only if root has an authorized key) | `/etc/ssh/sshd_config.d/00-relay-hardening.conf` |

## Nodes

Paired nodes come from the OwnBase API (see [`docs/node-pairing.md`](../docs/node-pairing.md)). `relay-agent` polls
`GET /api/relay/desired-state` every 5 seconds and makes the relay match it: one WireGuard peer per node and its
block of public ports, forwarded for TCP and UDP. It checks the API's answer first: every address must be a node
address in `10.66.0.0/24` and every port must be in `PORT_MIN`..`PORT_MAX` (30000-39999 by default), so a
compromised API can't forward SSH or route anywhere but to nodes.

Install it after `setup.sh`, with the token from the app's `Relay__AgentToken` on stdin:

```sh
read -rs T && printf %s "$T" | API_URL=https://app.example.com bash setup-agent.sh; unset T
journalctl -u relay-agent -f        # "applied: ..." on every change
```

It owns every `[Peer]` in `wg0.conf` and `/etc/relay/forwards.d/50-agent.nft`. Installing it removes peers added by
hand, the old `relay-add-node` / `relay-remove-node` helpers and their per-node forward files; other files in
`forwards.d`, such as `00-proxy.nft` from `setup-proxy.sh`, stay. If the API is
unreachable it keeps the current state.

The node config routes all of its traffic through the relay (`AllowedIPs = 0.0.0.0/0`), so game servers see
players' real IPs. The node's private key never leaves its PC.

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
- Egress limits for nodes, and DDoS protection (Bluehost has no game-grade filtering).
