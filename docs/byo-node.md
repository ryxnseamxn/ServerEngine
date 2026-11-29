# Bring-your-own node (Windows)

Status: design draft and early benchmarks (2026-11-26). Nothing here is built yet.

## Goal

Customers host game servers on their own PCs, which are mostly Windows. Wings is Linux-only and runs as
root with the Docker socket, so it has to run somewhere isolated from the customer's machine. Setup must
be one installer with no Linux, Docker or router knowledge required.

## Architecture

```
Players ──► Relay (Bluehost VPS, public IP) ══WireGuard══► Customer PC
                                                          └─ isolated Linux VM (QEMU + WHPX)
                                                             ├─ Docker Engine (default runtime: gVisor)
                                                             ├─ wings
                                                             └─ node agent (pairing, tunnel, updates)
```

- **Relay:** the existing Bluehost VPS subscription. It only forwards packets, so it needs little CPU or
  RAM, and it hides customers' home IPs. Before relying on it, check:
  - Its bandwidth cap: all game traffic passes through it.
  - That it handles UDP and WireGuard.
  - DDoS exposure: it has no game-grade filtering and is now a single target for every customer.
  - Its region: extra distance adds latency for players.
- **VM, not WSL2.** WSL is built to integrate with Windows. Root inside a WSL distro can likely re-mount
  `C:` (`mount -t drvfs`) even with automount off, so verify that before trusting WSL. A dedicated VM has no
  shared folders, clipboard or guest integration. QEMU with the Windows Hypervisor Platform (WHPX) also
  works on Windows Home, where Hyper-V is unavailable, so there is a single backend to maintain.

## Isolation layers

1. **gVisor (`runsc`)** as Docker's default runtime inside the VM. Wings doesn't need to know. A container
   escape has to beat gVisor, then the VM.
2. **VM boundary:** fixed-size disk, hard memory and CPU caps set from the Windows side.
3. **Egress only to the relay.** Windows-side firewall rules (not rules in the VM, which root can undo)
   allow only the relay's WireGuard endpoint, so the VM can't reach the home LAN or the internet directly.
4. **Don't trust our own control plane.** The agent runs only allow-listed images pinned by digest, and it
   verifies signed agent and VM-image updates. A compromised panel must not mean code execution on every
   customer PC.
5. **Clean uninstall:** delete the VM and its disk, and nothing stays behind on Windows.

The remaining path to the customer's files is gVisor escape + hypervisor escape + firewall bypass, the
same isolation model cloud providers use. Not zero risk: resource contention with the customer's own
gaming, ISP terms of service, and our ToS/liability still need handling.

## Installer UX

1. Download and run the signed `Setup.exe`. The UAC prompt appears once.
2. Preflight: virtualization is enabled in the BIOS, enough RAM and disk are free. Failures show plain-language help.
3. Silent install:
   - Enable the Windows Hypervisor Platform feature.
   - Install QEMU and the VM image (~300–500 MB).
   - Register a Windows service that starts the VM at boot.
4. Reboot, only if the hypervisor feature wasn't already on. Setup resumes after the reboot.
5. Pairing: the browser opens to the site, "Approve this PC?", one click (device-code style).
6. Tray app: status, pause hosting, RAM slider, uninstall.

Build pieces:
- **Installer:** Inno Setup or WiX.
- **Windows service and tray app:** .NET.
- **VM image:** built in CI from a Dockerfile.
- **API:** pairing endpoints, a node-agent token, and per-node WireGuard config.

Hoops that can't be removed: admin rights, sometimes one reboot, and BIOS virtualization (detect and guide).

Requirements:
- A code-signing certificate (e.g. Microsoft Trusted Signing) is required to avoid SmartScreen warnings.
- Submit builds to antivirus vendors early.

Risks to test early:
- Kernel anti-cheat (Vanguard, FACEIT) with the hypervisor feature on.
- FPS cost while the customer plays. Consider auto-pausing hosting while a full-screen game runs.

## Benchmarks: gVisor overhead

Setup:
- Apple Silicon Mac, Docker Desktop VM (arm64, 6.4 kernel).
- Nested Docker 27 with gVisor `release-20261116.0` (systrap platform: no nested KVM, as expected inside a
  customer VM too).
- Scripts in [`bench/`](bench/).

Treat these as relative numbers. Production is x86 under QEMU+WHPX, so re-run them there.

### Network (game-side endpoint under each runtime, load generator under runc; 2 runs each)

| Test | runc | gVisor |
|---|---|---|
| UDP round trip p50 / p99 (120 B) | 158 / ~240 µs | 269 / ~400 µs |
| 200 B UDP at 50 Mbit/s (~31k pkt/s) | 0% loss | 0–0.31% loss |
| Uncapped 200 B UDP flood | ~250k pkt/s, ~0.1% loss | ~85k pkt/s delivered, ~55% loss |
| TCP throughput | ~55 Gbit/s | ~31 Gbit/s |

Conclusions:
- About +0.1 ms per packet, negligible next to internet latency.
- Game-scale packet rates are fine; a busy server sends a few thousand packets per second.
- gVisor's network stack saturates near ~85k pkt/s, far above game needs.

### Minecraft (Paper 1.21.4, 4 CPU / 4 GB, seed 8675309, Chunky radius 320 = 1681 chunks)

| Runtime | Startup (Paper "Done") | Chunk pre-gen |
|---|---|---|
| runc | not captured | 1:17 (~22 chunks/s) |
| gVisor | pending | pending |

The gVisor run was still in progress when this was written. Run `bench/mc.sh runc` and `bench/mc.sh runsc`
inside the nested Docker to fill this in.

### Reproduce

```sh
docker run -d --privileged --name gvbench -v "$PWD/docs/bench/daemon.json:/etc/docker/daemon.json:ro" docker:27-dind
# inside gvbench: install gVisor (verify the .sha512), plus python3 for the result parsing
docker exec gvbench sh -c 'apk add -q curl python3 && cd /tmp && U=https://storage.googleapis.com/gvisor/releases/release/20261116.0/aarch64 && curl -fsSLO $U/gvisor.tar.bz2 && curl -fsSLO $U/gvisor.tar.bz2.sha512 && sha512sum -c gvisor.tar.bz2.sha512 && mkdir g && tar xjf gvisor.tar.bz2 -C g && cp -r g/* /usr/local/bin/'
docker cp docs/bench/. gvbench:/
# then build the nettool image (python:3.13-alpine + iperf3 + udp_rtt.py), create network "bench",
# and run: sh /net.sh runc|runsc ; sh /mc.sh runc|runsc
```

Still to test:
- UDP through QEMU networking plus the WireGuard relay (TCP through the relay works, see "Relay test" below).
- Starting the VM at boot as a Windows service with no user logged in.
- Wings itself running with `runsc` as the default runtime (logs, stats, console attach).

## Relay test (2026-11-28)

First end-to-end test of the relay ([`relay/`](../relay/)) with a Mac standing in for a customer node.

Setup:
- **Relay:** Ubuntu 24.04 KVM VPS, configured by `relay/setup.sh`.
- **Node:** a Mac behind home NAT running the WireGuard app with the config from
  `relay-add-node test-mc tcp:25565` (full tunnel, `AllowedIPs = 0.0.0.0/0`). No router changes.
- **Server:** Paper 26.3 on Java 25. Minecraft 26.1+ refuses to start on Java 21.

Results:

| Check | Result |
|---|---|
| Node egress leaves via the relay (`curl ifconfig.me` shows the relay IP) | Pass |
| Outside status checks (mcstatus.io, mcsrvstat.us) reach Paper through the relay | Pass |
| Whitelisted player joins from another network | Pass |
| Paper sees the player's real public IP, not `10.66.0.1` | Pass |
| Bedrock phone on another network joins via Geyser (UDP + TCP through the relay) | Pass, after the fixes below |

Findings:
- **Real player IPs survive** because the node routes all traffic through the tunnel, so the relay needs no
  source NAT on inbound connections. Bans and IP-based plugins keep working.
- **"No route to host" means the node is offline.** WireGuard answers with ICMP host-unreachable when it
  has no live session with the node. One early failure was a cached status check from before the tunnel came up.
- **Nodes can't SSH to the relay**, by design (`iifname "wg0" drop`). While a machine's tunnel is on, its SSH
  to the relay goes through the tunnel and is dropped. Admin machines shouldn't double as test nodes, or need
  to drop the tunnel to manage the relay.
- **Fixed:** `setup.sh` enabled `relay-firewall.service` without starting it. The rules were loaded either way,
  but the service showed as inactive until the next boot.

### UDP: Bedrock via Geyser

Geyser + Floodgate on the same Paper server, so a Bedrock phone on cellular could join. It failed at first.
A capture on the relay showed outside UDP pings arriving and being forwarded to the node, but no replies.
The relay was fine. Geyser was the cause:
- **Geyser now defaults to `transport: nethernet`** (Bedrock's WebRTC transport). In that mode it doesn't answer
  RakNet pings at all, so status sites show it offline even on `127.0.0.1`.
- **NetherNet's built-in signaling runs over TCP** on the Bedrock port. Forwarding only UDP 19132 means
  clients never find the server.
- **STUN-discovered addresses flip** between the relay IP and the home IP as the tunnel goes up and down.

Working setup:

| Port | Use |
|---|---|
| UDP 19132 | RakNet (classic Bedrock transport) |
| TCP 19132 | NetherNet signaling |
| UDP 19133 | NetherNet WebRTC (`webrtc-port`) |

Geyser config: `transport: both`, `webrtc-port: 19133`, `signaling.advertise-addresses: ["<relay IP>"]`.

Takeaways for the product:
- **One game can need several ports across TCP and UDP.** The forwards on the relay must come from each egg's
  full port list, not a single port per server.
- **Plugins that advertise an address must advertise the relay's**, not whatever STUN finds. The node agent
  should set this when it installs Geyser (and any similar plugin).

Not covered yet:
- Other UDP games (e.g. Valheim). Bedrock via Geyser covers the UDP path itself.
- Latency and throughput through the relay, and MTU under real play.
- The node running inside the QEMU VM on Windows instead of a Mac.
- Hostname routing (mc-router) so customers can share port 25565.
- Peers and forwards driven by the API instead of `relay-add-node`.
