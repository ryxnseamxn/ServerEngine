# Runs inside the image under virt-customize. The build host's resolver (systemd-resolved on 127.0.0.53) isn't
# reachable from the build appliance, so apt gets a public one; virt-customize restores resolv.conf afterwards.
set -eu
ip -br addr
rm -f /etc/resolv.conf
echo 'nameserver 1.1.1.1' > /etc/resolv.conf
export DEBIAN_FRONTEND=noninteractive
apt-get -q update
apt-get -q -y install docker.io
