# Node VM image

`build.sh` turns a pinned Ubuntu 24.04 cloud image into the node VM's OS disk, `ownbase-node.qcow2` (compressed, for
QEMU). Run it on Linux x86_64 with `libguestfs-tools` and `qemu-utils` installed:

```sh
bash node/image/build.sh            # writes node/image/out/
```

## What's baked in

- Docker (Ubuntu's `docker.io`) with an explicit bridge subnet and the tunnel MTU (`/etc/docker/daemon.json`).
- wings v1.0.0 and its systemd unit. It starts once `/etc/pelican/config.yml` exists and the data disk is mounted.
- The data disk: the second virtio disk, serial `ownbase-data`, mounted at `/var/lib/pelican` (game servers' files,
  wings' state). `ownbase-data-format.service` formats it on its first boot, only if it has no filesystem at all, so
  replacing the OS disk with a newer image keeps every server's files.
- The uplink config: the NIC gets `10.0.2.15/24` on QEMU's user-mode NAT, with no default route.
- Kernel options `nousershstk ibt=off`, which keep QEMU+WHPX from crashing the guest (see
  [`docs/byo-node.md`](../../docs/byo-node.md)).
- No self-updates: `unattended-upgrades` and snapd removed, apt timers masked. Nodes update by installing a newer image.
- cloud-init stays, for the per-node seed, but doesn't touch networking.

Pinned inputs (URL and SHA-256) are at the top of `build.sh`. Bump them deliberately and soak-test the result.

## Per-node seed

Everything that differs per node arrives on first boot as a cloud-init NoCloud seed (an ISO labelled `cidata`
with `user-data` and `meta-data`). The host service writes it during pairing
([`node/host/Vm/SeedWriter.cs`](../host/Vm/SeedWriter.cs)); this is the same seed written by hand, for testing. `<n>`
is the node's tunnel address on the relay.

```yaml
#cloud-config
hostname: node-<n>
users:
  - name: ryan
    groups: [sudo, docker]
    sudo: ALL=(ALL) NOPASSWD:ALL
    ssh_authorized_keys: [<public key>]
write_files:
  - path: /etc/systemd/network/10-uplink.network.d/relay.conf
    content: |
      # Only the encrypted tunnel leaves through the host NAT.
      [Route]
      Destination=<relay IP>/32
      Gateway=10.0.2.2
  - path: /etc/systemd/network/90-wg0.netdev
    content: |
      [NetDev]
      Name=wg0
      Kind=wireguard
      MTUBytes=1380

      [WireGuard]
      PrivateKeyFile=/etc/systemd/network/wg0.key

      [WireGuardPeer]
      PublicKey=<relay public key>
      Endpoint=<relay IP>:51820
      AllowedIPs=0.0.0.0/0
      PersistentKeepalive=25
  - path: /etc/systemd/network/90-wg0.network
    content: |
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
  - path: /etc/systemd/network/wg0.key
    owner: root:systemd-network
    permissions: "0640"
    content: <node private key>
  - path: /etc/pelican/config.yml
    permissions: "0600"
    content: |
      <the node's configuration from the panel>
runcmd:
  - [systemctl, restart, systemd-networkd]
  - [systemctl, start, wings]
```

The SSH user is for development only; production nodes ship without one.
