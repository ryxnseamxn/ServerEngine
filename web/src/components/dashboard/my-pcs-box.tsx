import { useState } from "react";
import { apiDelete } from "../../lib/api";
import { Node } from "../../lib/framing";

/** Always the newest node release (.github/workflows/node-release.yml uploads this name to every release). */
const INSTALLER_URL = "https://github.com/ryxnseamxn/ServerEngine/releases/latest/download/OwnBaseNodeSetup.exe";

/** The signed-in user's paired PCs, with what each shares and a way to unpair it. */
export function MyPcsBox({ nodes, onUnpaired }: { nodes: Node[] | null; onUnpaired: (id: number) => void }) {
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
    <section className="box">
      <header className="flex items-center justify-between gap-3">
        <h3>Your PCs</h3>
        <a className="btn btn-alt !px-3 !py-1 text-sm" href={INSTALLER_URL}>
          Download for Windows
        </a>
      </header>
      {pcs.length === 0 ? (
        <p className="text-sm">
          No PCs yet. Download OwnBase, install it on a Windows PC and approve it to host your servers there.
        </p>
      ) : (
        <ul className="divided">
          {pcs.map((pc) => (
            <li key={pc.id}>
              <span className="text-sm font-bold text-ink">{pc.name}</span>
              <OnlineChip pc={pc} />
              <button type="button" className="btn btn-alt float-right !px-3 !py-1 text-sm"
                disabled={busyId === pc.id} onClick={() => void unpair(pc)}>
                {busyId === pc.id ? "Unpairing…" : "Unpair"}
              </button>
              <div className="text-sm text-bodytext">
                {pc.cpuPercent / 100} cores, {Math.round(pc.memoryMB / 1024)} GB memory, {Math.round(pc.diskMB / 1024)} GB disk
              </div>
            </li>
          ))}
        </ul>
      )}
      {error ? (
        <span className="chip chip-err mt-3">
          <span className="chip-dot" />
          {error}
        </span>
      ) : null}
    </section>
  );
}

function OnlineChip({ pc }: { pc: Node }) {
  const lastSeen = pc.lastSeenAt ? `Last seen ${new Date(pc.lastSeenAt).toLocaleString()}` : "Never seen online";
  return (
    <span className={`chip ${pc.isOnline ? "chip-ok" : "chip-muted"} ml-2`} title={lastSeen}>
      <span className="chip-dot" />
      {pc.isOnline ? "Online" : "Offline"}
    </span>
  );
}
