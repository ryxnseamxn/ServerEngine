# Node pairing (design draft)

Status: built 2026-12-13 (API, approval page, relay agent, host service); end-to-end test pending. Context: [byo-node.md](byo-node.md).

Pairing turns a PC with the installer on it into a working node: it replaces the seed that was written by hand
for the Windows VM test. After one click in the browser, the PC has its tunnel to the relay, a Pelican node
with public ports, and the wings config. Nobody touches the relay, the panel or a terminal.

## Flow

Device-code style (like signing in to a TV app, RFC 8628):

```
Host service (PC)                    OwnBase API                              Relay
 1. generate WireGuard keypair
 2. POST /api/node-pairing ────────► store pairing: public key, hostname, specs
    ◄──────── device code (secret), user code "KDJF-8821", expiry 10 min
 3. open browser to /pair?code=KDJF-8821
                                     4. user signs in, sees "Approve this PC?"
                                        (hostname, CPU, RAM, disk), picks the RAM
                                        to share, clicks Approve
                                     5. on approve:
                                        - assign tunnel address 10.66.0.<n>
                                          and a block of public ports
                                        - create the Pelican node and its
                                          allocations (alias = relay IP)
                                        - add the peer and forwards to the
                                          relay's desired state ──────────────► 6. agent applies it
 7. poll POST /api/node-pairing/token
    ◄──────── node id, agent token, tunnel config, wings config
 8. write the seed, boot the VM
                                     9. node is "pairing" until wings answers
                                        through the relay, then "available"
```

- **The private key never leaves the PC.** The host service generates it and sends only the public key, unlike
  `relay-add-node`, which generates it on the relay.
- **Device code:** 32 random bytes, stored hashed, single use, valid for 10 minutes. The user code is short,
  rate-limited and shown on the approval page together with the PC's hostname and specs, so a user who is
  tricked into typing someone else's code can see that it isn't their PC.
- **Agent token:** a long random token returned once in step 7 and stored hashed. The host service uses it later
  for heartbeats, config updates and unpairing. Revoking it unpairs the node.

## Relay control: the relay pulls, the API never logs in

A small agent on the relay polls `GET /api/relay/desired-state` every few seconds with its own token and
reconciles WireGuard peers (`wg syncconf`) and the nftables forwards to match. The response lists peers
(public key, tunnel address) and forwards (protocol, port range, tunnel address).

Why pull rather than the API running `relay-add-node` over SSH:
- The API holds no root SSH key. A compromised API can change peers and forwards, which is bad, but it can't
  run commands on the relay.
- The relay opens no new port.
- The database is the source of truth, so a rebuilt relay converges on its own, and a second relay is a second
  agent with its own token.

The agent replaces `relay-add-node` and `relay-remove-node`. It's a short script or a small binary running as a
systemd service with `CAP_NET_ADMIN`.

## Public ports

All nodes on a relay share its public IP, so each node gets its own block of ports, TCP and UDP both forwarded.
The owner picks how many on the approval page and can change it later from the dashboard, up to a cap (proposal:
50) so one node can't take a relay's whole range. A change adds or removes Pelican allocations and updates the
relay's desired state; ports with a server on them can't be removed. Allocations bind `0.0.0.0` and carry the
relay IP as their alias, which is what the dashboard shows. Only one node can have 25565, so most Minecraft
players will type a port; SRV records under our domain can hide it later.

## What the API creates

- **Pelican node:** FQDN `n<n>.nodes.<domain>` (the relay's Caddy already routes that to `10.66.0.<n>:8080`),
  scheme https on 443, behind proxy, memory and disk from the approval page.
- **Allocations:** the node's port block, `ip 0.0.0.0`, `alias <relay IP>`.
- **Wings config:** from Pelican's node configuration endpoint, passed through to the PC.
- **Database:** `Node` gains owner user id, kind (`byo`), tunnel address, WireGuard public key, port block,
  agent token hash, paired-at and last-seen-at. A new `NodePairing` table holds pending pairings. The relay's
  IP, public key and subnet stay in configuration until there is a second relay.

## Unpairing

From the dashboard, or from the host service on uninstall (agent token). Refused while the node has rentals.
It deletes the Pelican node, then drops the peer and forwards from the desired state, and the relay agent
removes them.

## The seed on Windows

The host service writes the NoCloud seed as an ISO (labelled `cidata`) with a .NET library such as DiscUtils,
installs the egress filters ([isolation layer 3](byo-node.md#isolation-layers)), then boots QEMU with the seed,
as in [node/image/README.md](../node/image/README.md). The seed holds the tunnel private key and wings token, so
it lives in a directory only the service account and administrators can read. The PC's owner can read it either
way; the isolation protects their PC from the servers, not the servers from them.

## Build order

1. Database changes, pairing endpoints, the approval page in the web app.
2. Relay agent and the desired-state endpoint; retire `relay-add-node`.
3. Pelican node and allocation creation.
4. Pairing in the host service ([node/host](../node/host/README.md) already runs the VM from a seed): generate the key,
   run the flow, write the seed. Test end to end on the current PC.

## Decisions

- **Only the PC's owner rents on it.** A BYO node runs servers for its owner's account and nobody else's, so
  the scheduler must never place another customer's server there.
- **The owner sets the port count**, within the cap above.
- **One relay holds up to 253 nodes** (its /24 tunnel subnet). A second relay or a wider subnet comes later.
