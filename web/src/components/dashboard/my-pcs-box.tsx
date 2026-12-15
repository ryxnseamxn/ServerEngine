import { useState } from "react";
import { apiDelete } from "../../lib/api";
import { ControlAction, FramedRental, Node } from "../../lib/framing";
import { RentalCard } from "./rental-card";

/** Always the newest node release (.github/workflows/node-release.yml uploads this name to every release). */
const INSTALLER_URL = "https://github.com/ryxnseamxn/ServerEngine/releases/latest/download/OwnBaseNodeSetup.exe";

/** The signed-in user's paired PCs, each with its heartbeat, the servers it hosts and a way to unpair it. */
export function MyPcsBox({
  nodes,
  rentals,
  busyIds,
  onAction,
  onUnpaired,
}: {
  nodes: Node[] | null;
  rentals: FramedRental[];
  busyIds: ReadonlySet<number>;
  onAction: (id: number, action: ControlAction) => void;
  onUnpaired: (id: number) => void;
}) {
  const pcs = nodes?.filter((n) => n.isPaired) ?? [];
  const [error, setError] = useState<string | null>(null);
  const [busyId, setBusyId] = useState<number | null>(null);

  const unpair = async (pc: Node) => {
    if (!window.confirm(`Unpair ${pc.name}? It stops hosting servers and has to be paired again to come back.`)) return;
    setBusyId(pc.id);
    setError(null);
    try {
      await apiDelete(`/api/nodes/${pc.id}/pairing`);
      onUnpaired(pc.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Unpairing failed.");
    } finally {
      setBusyId(null);
    }
  };

  return (
    <section className="panel panel-feature" aria-labelledby="pcs-title">
      <header className="panel-head">
        <h2 id="pcs-title" className="section-title">Your PCs</h2>
        <a className="btn btn-secondary btn-sm" href={INSTALLER_URL}>
          Download for Windows
        </a>
      </header>

      {error ? <p className="alert alert-err mb-4" role="alert">{error}</p> : null}

      {nodes === null ? (
        <div className="space-y-3" aria-busy="true" aria-label="Loading your PCs">
          <div className="skeleton w-1/3" />
          <div className="skeleton w-2/3" />
        </div>
      ) : pcs.length === 0 ? (
        <p className="empty">
          No PCs yet. Download OwnBase, install it on a Windows PC and approve it to host your servers there.
        </p>
      ) : (
        <ul className="list-none p-0">
          {pcs.map((pc) => (
            <li key={pc.id} className="pc">
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div className="min-w-0">
                  <div className="pc-head">
                    <span className="pc-name">{pc.name}</span>
                    <OnlineChip pc={pc} />
                  </div>
                  <div className="pc-meta">
                    {pc.cpuPercent / 100} cores, {Math.round(pc.memoryMB / 1024)} GB memory, {Math.round(pc.diskMB / 1024)} GB disk
                  </div>
                </div>
                <button type="button" className="btn btn-danger btn-sm"
                  disabled={busyId === pc.id} onClick={() => void unpair(pc)}>
                  {busyId === pc.id ? "Unpairing…" : "Unpair"}
                </button>
              </div>
              <PcServers rentals={rentals.filter((r) => r.node.id === pc.id)} busyIds={busyIds} onAction={onAction} />
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}

function PcServers({
  rentals,
  busyIds,
  onAction,
}: {
  rentals: FramedRental[];
  busyIds: ReadonlySet<number>;
  onAction: (id: number, action: ControlAction) => void;
}) {
  if (rentals.length === 0) return <p className="empty mt-3">No servers on this PC yet.</p>;
  return (
    <ul className="server-list">
      {rentals.map((r) => (
        <RentalCard key={r.id} rental={r} isBusy={busyIds.has(r.id)} onAction={onAction} />
      ))}
    </ul>
  );
}

function OnlineChip({ pc }: { pc: Node }) {
  const lastSeen = pc.lastSeenAt ? `Last seen ${new Date(pc.lastSeenAt).toLocaleString()}` : "Never seen online";
  return (
    <span className={`chip ${pc.isOnline ? "chip-ok" : "chip-muted"}`} title={lastSeen}>
      {pc.isOnline ? "Online" : "Offline"}
    </span>
  );
}
