#!/usr/bin/env bash
# Installs relay-agent, which keeps this relay's WireGuard peers and game-port forwards in line with the OwnBase API.
# Run as root after setup.sh, with the agent token on stdin so it never shows on screen:
#   read -rs T && printf %s "$T" | API_URL=https://app.example.com bash setup-agent.sh; unset T
# The agent replaces relay-add-node / relay-remove-node: it rewrites every [Peer] in wg0.conf and its own
# /etc/relay/forwards.d/50-agent.nft, so peers added by hand are removed on its first run.
set -euo pipefail

PORT_MIN="${PORT_MIN:-30000}"
PORT_MAX="${PORT_MAX:-39999}"

die() { printf '\033[31merror:\033[0m %s\n' "$*" >&2; exit 1; }
[[ $EUID -eq 0 ]] || die "run as root"
[[ ${API_URL:-} =~ ^https:// ]] || die "set API_URL to the app's https URL"
[[ -f /etc/relay/env ]] || die "run setup.sh first"
token=$(cat)
[[ -n $token ]] || die "pass the agent token on stdin"

apt-get install -yq jq >/dev/null

umask 077
cat > /etc/relay/agent.env <<EOF
API_URL=${API_URL%/}
AGENT_TOKEN=${token}
PORT_MIN=${PORT_MIN}
PORT_MAX=${PORT_MAX}
EOF
umask 022

cat > /usr/local/sbin/relay-agent <<'AGENT'
#!/usr/bin/env bash
# Polls the API's desired state (paired nodes' peers and port blocks) and applies it when it changes.
# The API is trusted only so far: every address must be a node address in the tunnel subnet and every port must
# be inside PORT_MIN..PORT_MAX, so a compromised API can't forward SSH or route to anything but nodes.
set -uo pipefail
. /etc/relay/env
. /etc/relay/agent.env
STATE=/var/lib/relay-agent
CONF=/etc/wireguard/wg0.conf
FORWARDS=/etc/relay/forwards.d
mkdir -p "$STATE"

log() { echo "$*"; }

valid() {
  jq -e --arg pfx "$WG_SUBNET." --argjson min "$PORT_MIN" --argjson max "$PORT_MAX" '
    def node: startswith($pfx) and (ltrimstr($pfx) | test("^[0-9]{1,3}$")) and (ltrimstr($pfx) | tonumber | . >= 2 and . <= 254);
    (.peers | type == "array") and (.forwards | type == "array")
    and all(.peers[]; (.publicKey | test("^[A-Za-z0-9+/]{43}=$")) and (.address | node))
    and all(.forwards[]; (.first | type == "number") and (.last | type == "number")
                         and .first >= $min and .last <= $max and .first <= .last and (.address | node))' "$1" >/dev/null
}

apply_peers() {
  local tmp; tmp=$(mktemp)
  awk '/^\[Peer\]/ { exit } NF { print }' "$CONF" > "$tmp"
  jq -r '.peers[] | "\n[Peer]\nPublicKey = \(.publicKey)\nAllowedIPs = \(.address)/32"' "$1" >> "$tmp"
  install -m 600 "$tmp" "$CONF" && rm -f "$tmp"
  wg syncconf wg0 <(wg-quick strip wg0)
}

apply_forwards() {
  local file="$FORWARDS/50-agent.nft" backup="$STATE/50-agent.nft.bak"
  [[ -f $file ]] && cp "$file" "$backup" || rm -f "$backup"
  { echo "# written by relay-agent from the API's desired state"
    jq -r --arg ifname "$PUB_IF" '.forwards[] | ("tcp", "udp") as $proto
      | (if .first == .last then "\(.first)" else "\(.first)-\(.last)" end) as $ports
      | "add rule ip relay_nat prerouting iifname \"\($ifname)\" \($proto) dport \($ports) dnat to \(.address)"' "$1"
  } > "$file"
  if ! nft -c -f /etc/relay/firewall.nft; then
    if [[ -f $backup ]]; then mv "$backup" "$file"; else rm -f "$file"; fi
    return 1
  fi
  nft -f /etc/relay/firewall.nft
}

while true; do
  if curl -fsS --max-time 15 -H "Authorization: Bearer $AGENT_TOKEN" "$API_URL/api/relay/desired-state" -o "$STATE/desired.json"; then
    if ! cmp -s "$STATE/desired.json" "$STATE/applied.json"; then
      if ! valid "$STATE/desired.json"; then
        log "rejected desired state: failed validation"
      elif apply_peers "$STATE/desired.json" && apply_forwards "$STATE/desired.json"; then
        cp "$STATE/desired.json" "$STATE/applied.json"
        log "applied: $(jq -c '{peers: (.peers | length), forwards: [.forwards[] | "\(.first)-\(.last)>\(.address)"]}' "$STATE/applied.json")"
      else
        log "applying desired state failed; will retry"
      fi
    fi
  else
    log "couldn't reach the API; keeping the current state"
  fi
  sleep 5
done
AGENT
chmod 755 /usr/local/sbin/relay-agent

# The old hand-run helpers would fight the agent. Their per-node forward files start with "# node:"; other files
# in forwards.d (00-proxy.nft from setup-proxy.sh) aren't the agent's and stay.
rm -f /usr/local/sbin/relay-add-node /usr/local/sbin/relay-remove-node
grep -lx '# node: .*' /etc/relay/forwards.d/*.nft 2>/dev/null | xargs -r rm -f || true

cat > /etc/systemd/system/relay-agent.service <<'EOF'
[Unit]
Description=OwnBase relay agent (WireGuard peers and port forwards from the API)
After=network-online.target wg-quick@wg0.service relay-firewall.service
Wants=network-online.target

[Service]
ExecStart=/usr/local/sbin/relay-agent
Restart=always
RestartSec=10

[Install]
WantedBy=multi-user.target
EOF
systemctl daemon-reload
systemctl enable relay-agent >/dev/null
systemctl restart relay-agent
sleep 8
journalctl -u relay-agent --no-pager -n 5
