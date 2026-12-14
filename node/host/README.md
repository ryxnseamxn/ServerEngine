# Node host service (Windows)

`ownbase-node-host.exe` runs as the Windows service `OwnBaseNode` (LocalSystem) and keeps the node VM running:

1. Pairs the PC on first start ([docs/node-pairing.md](../../docs/node-pairing.md)): generates its WireGuard key,
   offers it to the API and logs the approval link (`/pair?code=XXXX-XXXX`) to the event log and
   `pairing-code.txt`. Once the owner approves, it writes the seed from the API's answer and saves `node.json`.
2. Installs the egress filters: WFP filters that let the bundled QEMU send only WireGuard UDP to the relay
   (isolation layer 3 in [docs/byo-node.md](../../docs/byo-node.md#isolation-layers)).
3. Packs the per-node seed (`seed\user-data`, `seed\meta-data` in the data directory) into `seed.iso`.
4. Creates the VM's two disks: the OS disk, an overlay on the read-only base image that's rebuilt whenever the base
   image changes, and the data disk for game servers' files, created once at the size the owner shared plus 1 GB and
   never rebuilt. So updating the image never touches game data.
5. Runs QEMU with WHPX in a kill-on-close job object, so QEMU can't outlive the service. It restarts the VM if it
   exits, backing off from 5 seconds to 5 minutes.
6. On service stop, presses the guest's ACPI power button over QMP and kills QEMU after 30 seconds.

## Configuration

`appsettings.json` next to the executable, section `NodeHost`:

| Key | Default | |
|---|---|---|
| `ApiUrl` | (required) | the app's https URL, for pairing |
| `QemuDir` | `C:\Program Files\OwnBase\qemu` | bundled `qemu-system-x86_64.exe` and `qemu-img.exe` |
| `BaseImage` | `C:\Program Files\OwnBase\ownbase-node.qcow2` | the image from `node/image` |
| `DataDir` | `C:\ProgramData\OwnBase\node` | `node.json`, seed, `seed.iso`, `os.qcow2`, `data.qcow2`, `serial.log` |
| `DevSshPort`, `DevSshKey` | none | development only: forward `127.0.0.1:port` to the VM's SSH, for a `dev` user with this key |

The VM's CPUs and memory come from pairing (what the owner chose to share, plus 1 GB for the VM itself).

The data directory holds the agent token, the tunnel private key and the wings token, so `install` limits it to SYSTEM
and Administrators. While the PC waits to be paired, the approval link is in `C:\ProgramData\OwnBase\pairing-link.txt`,
outside it, where the signed-in user can read it.

## Setup commands

The installer ([`node/installer`](../installer)) runs these elevated. Each is safe to run again.

| Command | |
|---|---|
| `check` | prints whether the PC can host; the exit code says what's missing (`Setup/Prerequisites.cs`): 0 ready, 10 Windows Hypervisor Platform off, 11 virtualization off in the BIOS, 12 Windows too old, 13 restart needed |
| `install` | locks the data directory, creates or updates the `OwnBaseNode` service (delayed auto-start, restart on failure) and starts it |
| `stop` | stops the service, before an upgrade replaces its files |
| `uninstall [--delete-data]` | stops and deletes the service and removes the egress filters; the VM's disks stay unless `--delete-data` |
| `remove-filters` | removes only the egress filters |

## Build

```sh
dotnet publish node/host -c Release --self-contained -p:PublishSingleFile=true -o out/host
```

Logs go to the Application event log (warnings and errors), the guest console to `serial.log`.

## Tested (2026-12-13, Windows 11 Pro, QEMU 20261211)

- The VM booted from the seed, the tunnel came up and wings answered through the relay; from root in the VM the
  host's SSH, RPC and SMB were blocked.
- Service stop: the guest logged "Power key pressed" and powered down cleanly, in under 2 seconds.
- QEMU killed: the service started a new VM.
- Service process killed: the job object took QEMU down with it, and Windows restarted the service, which started
  the VM again.

## Gotchas

- QEMU's Windows named-pipe chardev blocks startup until a client connects, so the service connects to the QMP pipe
  right after launch and keeps reading it for the VM's lifetime (unread events would fill the pipe and stall QEMU).
- QMP uses a named pipe, not a localhost TCP port, so other local programs can't reach it over the network stack.
