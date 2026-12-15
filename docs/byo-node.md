# Bring-your-own node (Windows)

Status: pairing, the relay agent and the host service are built and tested end to end (2026-12-14: a PC paired
through `/pair`, a rented Paper server answered players at the relay). The installer is tested on Windows 11
(2026-12-15: install, pair, rent, and an upgrade that rebuilt the OS disk and kept the data disk).

The API's heartbeat (`provisionerApi/Relay/NodeHeartbeat.cs`) probes each paired node's wings through the relay every
15 seconds, the way Pelican reaches it. A node it hasn't reached in 45 seconds shows as offline and can't be rented
on, and a provision whose node is unreachable waits up to 5 minutes for it before failing.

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
  shared folders, clipboard or guest integration.
- **Hypervisor: QEMU with the Windows Hypervisor Platform (WHPX)**, bundled at a pinned version, because it also
  runs on Windows Home. Its guest crashes traced to CET and stop with CET off in the guest kernel (11.5 hours clean
  under load); a multi-day soak is still to come. Hyper-V (Pro only) is the fallback (see
  [Hypervisor: QEMU+WHPX vs Hyper-V](#hypervisor-qemuwhpx-vs-hyper-v)). The isolation and installer sections below
  still describe the Hyper-V variant.

## Isolation layers

1. **gVisor (`runsc`)** as Docker's default runtime inside the VM. Wings doesn't need to know. A container
   escape has to beat gVisor, then the VM.
2. **VM boundary:** fixed-size disk, hard memory and CPU caps set from the Windows side.
3. **Egress only to the relay**, enforced on the Windows side (not by rules in the VM, which root can undo).
   Under Hyper-V, extended ACLs on the VM's switch port allow only the relay's WireGuard endpoint. Under QEMU,
   the host service installs Windows Filtering Platform (WFP) filters for the bundled
   `qemu-system-x86_64.exe` at the ALE connect layer, in its own sublayer at the highest weight, all with
   the hard-action flag: permit UDP to the relay on 51820, block all other IPv4 and IPv6.
   - **Why not Windows Firewall rules:** outbound Block rules on QEMU stopped the home LAN and the internet but
     not the Windows host itself. With root in the VM, `10.0.2.2` (QEMU's alias for the host's loopback) and
     the host's own LAN IP both reached SSH, RPC (135) and SMB (445): Windows Firewall doesn't filter a
     process's connections to its own machine, and QEMU's user networking turns every guest connection into
     one. WFP filters at the ALE connect layer do match them.
   - **Tested 2026-12-13** with the firewall rules disabled and the VM rebooted under the filters: the tunnel came
     up and wings answered through the relay, while the router, the LAN, the internet outside the tunnel, the
     relay outside WireGuard, QEMU's DNS, and the host (SSH, RPC, SMB via `10.0.2.2` and its LAN IP) were all
     blocked.
   - **Not an AppContainer:** QEMU runs in one (after granting it the window station and desktop, and using
     `\\?\` disk paths), but WHPX refuses it: `WHvGetCapability` returns `E_ACCESSDENIED`.
   - QEMU's own `restrict=on` isn't an option either: it also blocks the UDP tunnel.
4. **Don't trust our own control plane.** The agent runs only allow-listed images pinned by digest, and it
   verifies signed agent and VM-image updates. A compromised panel must not mean code execution on every
   customer PC.
5. **Clean uninstall:** delete the VM and its disk, and nothing stays behind on Windows.

The remaining path to the customer's files is gVisor escape + hypervisor escape + firewall bypass, the
same isolation model cloud providers use. Not zero risk: resource contention with the customer's own
gaming, ISP terms of service, and our ToS/liability still need handling.

## Installer UX

1. Download and run the signed `Setup.exe`. The UAC prompt appears once.
2. Preflight: Windows Pro or better, virtualization is enabled in the BIOS, enough RAM and disk are free.
   Failures show plain-language help.
3. Silent install:
   - Enable the Hyper-V feature.
   - Install the VM image (~300–500 MB) and create the VM, its internal switch, NAT and port ACLs.
   - Register a Windows service that starts the VM at boot.
4. Reboot, only if the hypervisor feature wasn't already on. Setup resumes after the reboot.
5. Pairing: the browser opens to the site, "Approve this PC?", one click (device-code style).
6. Tray app: status, pause hosting, RAM slider, uninstall.

Build pieces:
- **Installer:** [`node/installer`](../node/installer/README.md), Inno Setup around the host service's setup commands.
- **Windows service:** [`node/host`](../node/host/README.md) (.NET), pairs the PC, runs and isolates the VM.
- **Tray app:** .NET, not started.
- **VM image:** [`node/image/build.sh`](../node/image/build.sh), a pinned Ubuntu cloud image customized with `virt-customize`, built in CI. Game data lives on a second disk, so the OS image can be replaced.
- **API:** pairing endpoints, a node-agent token, and per-node WireGuard config ([node-pairing.md](node-pairing.md)).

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

Treat these as relative numbers. Production is x86 under Hyper-V, so re-run them there.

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
- Starting the VM at boot as a Windows service with no user logged in. A SYSTEM scheduled task started on demand
  works (see "Windows VM test"); start-at-boot doesn't have a test yet.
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
- Hostname routing (mc-router) so customers can share port 25565.
- Peers and forwards driven by the API instead of `relay-add-node`: built as `relay-agent` (see [node-pairing.md](node-pairing.md)).

## Windows VM test (2026-12-11)

The same game test as the relay test, with the node now a Linux VM on a Windows PC behind the Windows-side
egress firewall (isolation layer 3).

Setup:
- **Host:** Windows 11 Pro (build 26300), i5-14600KF, 64 GB RAM, Wi-Fi on a home network. Windows Hypervisor
  Platform on, Hyper-V off. QEMU from `C:\Program Files\qemu`.
- **Egress firewall:** four outbound Block rules on `qemu-system-x86_64.exe` ("ServerEngine VM: ..."). Together
  they leave only UDP 51820 to the relay and block all IPv6.
- **VM:** Ubuntu 24.04 cloud image (checksum verified) under a qcow2 overlay, 40 GB disk, 4 vCPU, 8 GB RAM,
  `-accel whpx -machine q35` (QEMU 11.1), user-mode networking with SSH forwarded to `127.0.0.1:2222` on
  the host, no display, serial console to a file. A cloud-init seed ISO adds one user with an SSH key and no password.
- **Started by** a scheduled task running as SYSTEM, so it outlives the SSH session that started it.
- **Relay:** `relay-add-node win-test tcp:25565 udp:19132 tcp:19132 udp:19133`.
- **Server:** Paper 26.3 build 273 on OpenJDK 25, with Geyser and Floodgate configured as in the relay test
  (`transport: both`, `webrtc-port: 19133`, `advertise-addresses: ["<relay IP>"]`, `auth-type: floodgate`).

Results:

| Check | Result |
|---|---|
| VM can't reach anything but the relay's WireGuard port | Pass. DNS, apt and direct IPs all fail until the tunnel is up |
| Tunnel up with no packages installed (see below) | Pass |
| VM egress leaves via the relay (`curl ifconfig.me` shows the relay IP) | Pass |
| 1380-byte packets with DF set through QEMU NAT and the tunnel | Pass, no fragmentation |
| Round trip, VM to relay | ~45 ms, 0% loss |
| Java join from the home network | Pass |
| Bedrock join via Geyser from home Wi-Fi and from cellular | Pass |
| Paper sees players' real public IPs, not `10.66.0.1` | Pass, for home and cellular |

### Findings

**The tunnel has to come up before anything else.** With the egress firewall on, cloud-init's `apt` calls (and
everything else) time out, so the first boot took about 9 minutes and `wireguard-tools` never installed. The
Ubuntu kernel has WireGuard built in, and systemd-networkd can configure it with no extra packages:

```ini
# /etc/systemd/network/90-wg0.netdev
[NetDev]
Name=wg0
Kind=wireguard
MTUBytes=1380

[WireGuard]
# root:systemd-network, mode 0640
PrivateKeyFile=/etc/systemd/network/wg0.key

[WireGuardPeer]
PublicKey=<relay public key>
Endpoint=<relay IP>:51820
AllowedIPs=0.0.0.0/0
PersistentKeepalive=25

# /etc/systemd/network/90-wg0.network
[Match]
Name=wg0

[Network]
Address=10.66.0.<n>/24
DNS=1.1.1.1
Domains=~.

[Route]
Destination=0.0.0.0/1

[Route]
Destination=128.0.0.0/1

# /etc/systemd/network/10-netplan-enp0s2.network.d/50-relay.conf
# Only the WireGuard endpoint goes out through QEMU NAT.
[Route]
Destination=<relay IP>/32
Gateway=10.0.2.2

[DHCPv4]
UseDNS=no

[DHCPv6]
UseDNS=no

[IPv6AcceptRA]
UseDNS=no
```

The two `/1` routes beat the DHCP default route without removing it, and the `/32` keeps the encrypted packets
on QEMU's NAT. The real VM image should ship with this in place, and with every package it needs baked in, so its
first boot never needs the internet before the tunnel is up. The agent then only has to drop in the key and the
node's address from pairing.

**QEMU user-mode networking is good enough.** It carried UDP and TCP game traffic and full-size tunnel packets.
Inbound connections don't need QEMU port forwards, since they arrive over the tunnel the VM itself started.

**Don't use `kernel-irqchip=off` with WHPX.** It's an old workaround that makes QEMU emulate the interrupt
controller itself. The first VM ran it for an hour without trouble, but once Docker and wings were running, systemd
(PID 1) segfaulted and the kernel panicked 4 minutes after boot, and a `system_reset` then hung at "Bringing up
secondary CPUs". With the flag removed, QEMU 11.1 boots in under a minute and the guest picks up Hyper-V's
enlightenments (`Hyper-V: LAPIC Timer Frequency`). It still crashed later; see the next section.

**Docker needs an explicit bridge subnet.** The tunnel's `0.0.0.0/1` + `128.0.0.0/1` routes overlap every private
range, so Docker refuses to start ("all predefined address pools have been fully subnetted"). Set it in
`/etc/docker/daemon.json`, along with the tunnel MTU:

```json
{"bip": "172.17.0.1/16", "mtu": 1380}
```

Wings' own network already uses an explicit subnet. Set its `docker.network.network_mtu` to 1380 as well.

**Other notes:**
- QEMU prints `host doesn't support requested feature: ... svm` on Intel CPUs. It's an AMD-only flag and harmless.
- `Win32_Processor.VirtualizationFirmwareEnabled` reads `False` once a hypervisor is running. Preflight checks
  must not treat that as "virtualization disabled in BIOS". Check `Win32_ComputerSystem.HypervisorPresent` too.
- The host went to sleep mid-test and dropped off the network. A node must keep the PC awake while hosting. The
  installer or tray app should handle that (e.g. `SetThreadExecutionState`, or a power plan with AC standby off).
- `windows.local` (mDNS) worked from a Mac on the same network but dropped out once while the PC was asleep.

### End to end through the app

The VM then ran Docker 29 and wings v1.0.0 as Pelican node 1. FQDN `n2.nodes.<domain>`, behind proxy on 443, reached
through the relay's Caddy proxy ([`relay/setup-proxy.sh`](../relay/setup-proxy.sh)), with one allocation
`0.0.0.0:25565` aliased to the relay IP. A Paper rental from the OwnBase dashboard was created by the panel, installed
by wings, and reachable from outside at the relay IP.

- **New panels have no eggs.** `POST /api/application/eggs/import` accepts an egg's YAML as the raw request body
  (`Content-Type: application/yaml`). A multipart upload is rejected.
- **Minecraft eggs need the EULA accepted.** The panel asks in its console, and OwnBase didn't, so the first server
  exited right after starting.

### Hypervisor: QEMU+WHPX vs Hyper-V

**QEMU+WHPX crashes the guest.** systemd (PID 1) segfaulted and the kernel panicked ("Attempted to kill init!
exitcode=0x0000008b") after 8, 51, 52 and 72 minutes of uptime. Load made it come sooner, but nothing reproduced it on
demand: 35 minutes of container churn, 21 minutes of systemd spawns, and 31 minutes of spawns plus 6 MB/s downloads
each passed. The host logged no machine-check errors or BSODs, and one crash happened with no Wi-Fi events at all.
With the full Hyper-V role enabled, the same VM panicked 47 seconds into boot.

**Hyper-V ran the same disk for 4 hours with no crash** (4 CPU, 8 GB static memory, Gen 2). Load: 1.13 million
`systemd-run` spawns (3.5 to 5 times QEMU's rate), a Paper server, and downloads through the tunnel at 2 MB/s.

**Root cause: CET shadow-stack state under WHPX.** Once the first fault reached the serial log, it read
`systemd[1]: segfault at 7b3d7b5fffb8 ... error 44`. Page-fault error `0x44` is user + shadow-stack access
(`X86_PF_SHSTK`, bit 6), and every crash's fault address ended in `...fffb8`. No guest process had shadow stacks
enabled (`x86_Thread_features` empty in all 173 `/proc/*/status`), so the CPU enforced CET state the guest never set:
it was corrupted outside the guest. systemd's own crash handler then faulted the same way until the kernel killed
PID 1. QEMU forces the CET CPUID bits on whenever Hyper-V supports them; upstream removed that override on
2026-12-08 (`632b0c71d3`, "do not override CET/IBT CPUID values … it causes instability on some systems").

| QEMU setup (Hyper-V role on) | Result |
|---|---|
| 2026-08-11 snapshot (WHPX fixes up to then) | Panic 47 s into boot |
| 2026-12-11 build (based on v11.2.0-rc3, without `632b0c71d3`) | Panic at 40 s idle, 9 min under load |
| Same, `-accel whpx,hyperv=off` | Panic at 20 min |
| Same, guest kernel booted with `nousershstk ibt=off` | No panic after 11.5 hours under load (1.64 million spawns, Paper running, downloads ~6 MB/s for 90 min then capped at 2 MB/s) |

With CET off in the guest kernel, the CPU ignores the per-task CET state, so the corruption is harmless. The cost is
CET exploit hardening inside the guest; Ubuntu 24.04 doesn't enable user shadow stacks for its own binaries anyway.
A QEMU with `632b0c71d3` should also allow hiding CET from the guest via `-cpu` flags (untested).

**Spawn rate isn't game performance.** `systemd-run` in a loop is a worst case for VM exits (cross-CPU wakeups,
timers, interrupt controller work, which QEMU handles in user mode on Windows). A game server is mostly one process
computing, which runs at native speed. Compare Paper tick times and packet rates before choosing on performance.

**Ubuntu updated itself mid-test.** `unattended-upgrades` installed util-linux and dbus and restarted services,
including the test load. Node images must not self-update; updates ship as tested image versions.

Setup notes:
- Convert with `qemu-img convert -O vhdx -o subformat=dynamic`, then `fsutil sparse setflag <file> 0`. Hyper-V
  refuses sparse VHDX files.
- Secure Boot needs `Set-VMFirmware -SecureBootTemplate MicrosoftUEFICertificateAuthority` for Ubuntu.
- An internal switch with `New-NetNat` on `10.0.2.0/24` and the host at `10.0.2.2` keeps QEMU's addressing. The
  guest matches the NIC with `[Match] Driver=hv_netvsc` and a static `10.0.2.15/24`, plus the same `/32` route to the
  relay.
- Isolation with `Add-VMNetworkAdapterExtendedAcl`: deny all both ways at weight 1, then allow outbound UDP to the
  relay with `-RemotePort 51820`, and inbound from the relay with `-RemotePort 51820` (the guest's local port is
  random). Weights must be unique per direction. Verified: the guest reaches nothing outside the tunnel.
- SSH from the host: `netsh interface portproxy` from `127.0.0.1:2222` to `10.0.2.15:22`, plus an ACL allowing it.

Not covered yet:
- gVisor as Docker's default runtime under wings.
- SFTP to the node (wings port 2022 isn't forwarded).
- Starting the VM at boot with no one logged in.
- Capturing the guest serial console under Hyper-V (COM1 named pipe) for crash diagnosis.
- Kernel anti-cheat and gaming FPS with the full Hyper-V role on.
- A QEMU build with `632b0c71d3`, and a multi-day soak on more than one PC.
- Game performance (tick time, packet rate) under QEMU+WHPX vs Hyper-V.
