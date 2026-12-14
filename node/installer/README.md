# Node installer (Windows)

`OwnBaseNodeSetup-<version>.exe` installs everything a PC needs to host game servers. It's an
[Inno Setup](https://jrsoftware.org/isinfo.php) wizard around the host service's own setup commands
([`node/host/README.md`](../host/README.md#setup-commands)), so the real work is in tested C#.

## What it does

1. Runs `ownbase-node-host check` before anything else. If virtualization is off in the BIOS/UEFI it stops and says
   how to fix it; if Windows Hypervisor Platform is off it turns it on later and asks for a restart.
2. Downloads the node image from the same GitHub release, checked against the SHA-256 compiled into the installer.
3. Installs to `C:\Program Files\OwnBase`: the host service, a trimmed QEMU (`qemu\`, see `fetch-qemu.ps1`) and the
   image (`images\ownbase-node-<version>.qcow2`), and writes `appsettings.json` (API URL, QEMU and image paths).
4. Runs `ownbase-node-host install`: locks the data directory, creates the `OwnBaseNode` service and starts it. The
   service starts pairing straight away, before any restart (pairing doesn't need the hypervisor).
5. The last page shows the approval link and opens it on Finish. "Pair this PC" in the Start menu opens it again
   later, or the dashboard once the PC is paired.

An upgrade is the same installer, newer: it stops the service, replaces the files and deletes the old image. The
service then rebuilds the VM's OS disk on the new image; game servers' files are on the separate data disk and stay.

Uninstall stops and removes the service and the egress filters, then asks whether to delete the game servers' data
(`C:\ProgramData\OwnBase\node`). Keeping it means reinstalling brings the same paired node back.

## Building

`.github/workflows/node-release.yml` builds it when a `node-v<version>` tag is pushed, and publishes a GitHub release
with the installer (also as `OwnBaseNodeSetup.exe`, which the dashboard's "Download for Windows" links to through
`releases/latest`), the image and `SHA256SUMS`:

```sh
git tag node-v0.1.3 && git push origin node-v0.1.3
```

The installer isn't code-signed yet, so Windows SmartScreen warns before running it ("More info", "Run anyway").

## QEMU

`fetch-qemu.ps1` downloads Stefan Weil's QEMU for Windows build (pinned by SHA-512), unpacks it with 7-Zip without
running it, and keeps `qemu-system-x86_64.exe`, `qemu-img.exe`, their DLLs and the four firmware files a q35 VM with
virtio-net needs: 169 MB instead of 1.1 GB. Tested by booting the node image from that set on Windows 11. QEMU is
GPL-2.0; `COPYING`, `COPYING.LIB` and `SOURCE.txt` (where the source is) ship with it.
