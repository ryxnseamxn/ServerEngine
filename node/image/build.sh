#!/usr/bin/env bash
# Builds the node VM image (qcow2 for QEMU, VHDX for Hyper-V) from a pinned Ubuntu cloud image.
# Needs Linux x86_64 with libguestfs-tools and qemu-utils. Usage: bash build.sh [out-dir]
set -euo pipefail

BASE_URL=https://cloud-images.ubuntu.com/releases/noble/release-20261017/ubuntu-24.04-server-cloudimg-amd64.img
BASE_SHA256=04e8f2461a16a44e78a370284471f29616cdd9baf1893df25807b71f985b6c94
WINGS_URL=https://github.com/pelican-dev/wings/releases/download/v1.0.0/wings_linux_amd64
WINGS_SHA256=384c869e94ce691474efe4443bfcdd393d7fa648dc4c3fef7ed8121188a60767
DISK_SIZE=40G

here=$(cd "$(dirname "$0")" && pwd)
out=${1:-$here/out}
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mkdir -p "$out"

fetch() {
  curl -fsSL -o "$2" "$1"
  echo "$3  $2" | sha256sum -c --quiet -
}

fetch "$BASE_URL" "$work/base.img" "$BASE_SHA256"
fetch "$WINGS_URL" "$work/wings" "$WINGS_SHA256"

qemu-img create -q -f qcow2 -F qcow2 -b "$work/base.img" "$work/node.qcow2" "$DISK_SIZE"

# --copy-in keeps the build user's ownership, so hand everything it touches back to root.
rootfs_paths=$(cd "$here/rootfs" && find etc | tr '\n' ' ')

virt-customize -a "$work/node.qcow2" --network \
  --run-command "$(cat "$here/install-packages.sh")" \
  --run-command 'apt-get purge -y --auto-remove unattended-upgrades snapd' \
  --copy-in "$here/rootfs/etc:/" \
  --run-command "cd / && chown root:root $rootfs_paths" \
  --upload "$work/wings:/usr/local/bin/wings" \
  --chmod 0755:/usr/local/bin/wings \
  --run-command 'systemctl enable docker wings' \
  --run-command 'systemctl mask apt-daily.timer apt-daily-upgrade.timer' \
  --run-command 'update-grub' \
  --run-command 'apt-get clean' \
  --link /run/systemd/resolve/stub-resolv.conf:/etc/resolv.conf \
  --truncate /etc/machine-id

qemu-img convert -O qcow2 -c "$work/node.qcow2" "$out/ownbase-node.qcow2"
qemu-img convert -O vhdx -o subformat=dynamic "$work/node.qcow2" "$out/ownbase-node.vhdx"
(cd "$out" && sha256sum ownbase-node.qcow2 ownbase-node.vhdx > SHA256SUMS)
cat "$out/SHA256SUMS"
