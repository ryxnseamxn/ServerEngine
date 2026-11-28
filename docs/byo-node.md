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
- UDP through QEMU networking plus the WireGuard relay.
- Starting the VM at boot as a Windows service with no user logged in.
- Wings itself running with `runsc` as the default runtime (logs, stats, console attach).
