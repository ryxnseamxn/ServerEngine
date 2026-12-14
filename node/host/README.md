# Node host service (Windows)

`ownbase-node-host.exe` runs as the Windows service `OwnBaseNode` (LocalSystem) and keeps the node VM running:

1. Pairs the PC on first start ([docs/node-pairing.md](../../docs/node-pairing.md)): generates its WireGuard key,
   offers it to the API and logs the approval link (`/pair?code=XXXX-XXXX`) to the event log and
   `pairing-code.txt`. Once the owner approves, it writes the seed from the API's answer and saves `node.json`.
2. Installs the egress filters: WFP filters that let the bundled QEMU send only WireGuard UDP to the relay
   (isolation layer 3 in [docs/byo-node.md](../../docs/byo-node.md#isolation-layers)).
3. Packs the per-node seed (`seed\user-data`, `seed\meta-data` in the data directory) into `seed.iso`.
4. Creates the VM's overlay disk on the read-only base image if there isn't one.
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
| `DataDir` | `C:\ProgramData\OwnBase\node` | `node.json`, seed, `seed.iso`, overlay disk, `serial.log` |
| `DevSshPort`, `DevSshKey` | none | development only: forward `127.0.0.1:port` to the VM's SSH, for a `dev` user with this key |

The VM's CPUs and memory come from pairing (what the owner chose to share, plus 1 GB for the VM itself).

The data directory holds the agent token, the tunnel private key and the wings token, so only SYSTEM and Administrators may read it:
`icacls C:\ProgramData\OwnBase /inheritance:r /grant:r SYSTEM:(OI)(CI)F Administrators:(OI)(CI)F`.

## Build and install

```sh
dotnet publish node/host -c Release --self-contained -p:PublishSingleFile=true -o out/host
```

```powershell
sc.exe create OwnBaseNode binPath= "C:\Program Files\OwnBase\ownbase-node-host.exe" start= auto DisplayName= "OwnBase node"
sc.exe failure OwnBaseNode reset= 3600 actions= restart/10000/restart/60000/restart/300000
sc.exe failureflag OwnBaseNode 1   # a crash exits non-zero; count that as a failure, not a clean stop
Start-Service OwnBaseNode
```

Uninstall: stop and delete the service, then `ownbase-node-host.exe remove-filters`. Logs go to the Application event
log (warnings and errors), the guest console to `serial.log`.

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
