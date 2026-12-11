#!/usr/bin/env bash
# Wings proxy for the relay. Run after setup.sh. See relay/README.md.
#
#   NODES_DOMAIN=nodes.example.com bash setup-proxy.sh
#
# Needs /etc/caddy/cloudflare.env with CLOUDFLARE_API_TOKEN=<token that can edit DNS for the zone>,
# and a DNS-only record *.<NODES_DOMAIN> pointing at the relay.
#
# n<i>.<NODES_DOMAIN> on port 443 is proxied to wings on <WG_SUBNET>.<i>:8080 over the tunnel, so the panel
# and players' browsers reach every node's wings API and console through one wildcard certificate.
# Safe to re-run.
set -euo pipefail

say()  { printf '\n\033[1m==> %s\033[0m\n' "$*"; }
die()  { printf '\033[31merror:\033[0m %s\n' "$*" >&2; exit 1; }

[[ $EUID -eq 0 ]] || die "run as root"
[[ -f /etc/relay/env ]] || die "run setup.sh first"
. /etc/relay/env
NODES_DOMAIN=${NODES_DOMAIN:-}
[[ $NODES_DOMAIN =~ ^[a-z0-9.-]+\.[a-z]+$ ]] || die "set NODES_DOMAIN, e.g. NODES_DOMAIN=nodes.example.com"
CF_ENV=/etc/caddy/cloudflare.env
grep -qs '^CLOUDFLARE_API_TOKEN=.' "$CF_ENV" || die "$CF_ENV must contain CLOUDFLARE_API_TOKEN=<token>"

say "Caddy with the Cloudflare DNS module"
if ! { command -v caddy >/dev/null && caddy list-modules 2>/dev/null | grep -qx 'dns.providers.cloudflare'; }; then
  tmp=$(mktemp)
  curl -fsSL -o "$tmp" "https://caddyserver.com/api/download?os=linux&arch=amd64&p=github.com/caddy-dns/cloudflare"
  install -m 755 "$tmp" /usr/local/bin/caddy; rm -f "$tmp"
fi
caddy version
id caddy >/dev/null 2>&1 || useradd --system --home /var/lib/caddy --create-home --shell /usr/sbin/nologin caddy
chown root:caddy /etc/caddy "$CF_ENV"; chmod 750 /etc/caddy; chmod 640 "$CF_ENV"

say "Caddyfile"
# Only .2-.254 are nodes; .1 is the relay itself and must not be reachable through the proxy.
cat > /etc/caddy/Caddyfile <<EOF
*.${NODES_DOMAIN} {
	tls {
		dns cloudflare {env.CLOUDFLARE_API_TOKEN}
	}
	@node header_regexp node Host ^n([2-9]|[1-9][0-9]|1[0-9][0-9]|2[0-4][0-9]|25[0-4])\.${NODES_DOMAIN//./\\.}$
	handle @node {
		reverse_proxy ${WG_SUBNET}.{re.node.1}:8080
	}
	respond 404
}
EOF
( set -a; . "$CF_ENV"; caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile >/dev/null 2>&1 ) \
  || die "Caddyfile is invalid: caddy validate --config /etc/caddy/Caddyfile"

cat > /etc/systemd/system/caddy.service <<'EOF'
[Unit]
Description=Caddy (wings proxy for relay nodes)
After=network-online.target wg-quick@wg0.service
Wants=network-online.target

[Service]
User=caddy
Group=caddy
EnvironmentFile=/etc/caddy/cloudflare.env
ExecStart=/usr/local/bin/caddy run --config /etc/caddy/Caddyfile --adapter caddyfile
Restart=on-failure
AmbientCapabilities=CAP_NET_BIND_SERVICE
NoNewPrivileges=true
ProtectSystem=full
PrivateTmp=true

[Install]
WantedBy=multi-user.target
EOF
systemctl daemon-reload
systemctl enable caddy >/dev/null
systemctl restart caddy

say "Firewall: TCP 443 from the internet"
# In forwards.d so relay-add-node refuses to forward tcp:443 to a node. Nodes still can't reach it:
# the input chain drops everything from wg0 before this rule.
echo "add rule inet relay input iifname \"$PUB_IF\" tcp dport 443 accept" > /etc/relay/forwards.d/00-proxy.nft
nft -c -f /etc/relay/firewall.nft
systemctl reload relay-firewall

say "Done"
echo "Node i's wings: https://n<i>.${NODES_DOMAIN} -> ${WG_SUBNET}.<i>:8080"
echo "Certificate progress: journalctl -u caddy -f"
