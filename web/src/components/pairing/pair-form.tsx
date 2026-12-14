import { useState } from "react";
import { apiPost } from "../../lib/api";
import { PairingDetails } from "../../lib/framing";
import { TextField } from "../common/form-fields";

const KEEP_FOR_PC_MB = 2048;
const MAX_DISK_MB = 30720;
const MAX_PORTS = 50;

/** What the owner shares from this PC; the API enforces the same limits. */
export function PairForm({ details, onApproved }: { details: PairingDetails; onApproved: () => void }) {
  const maxMemory = details.memoryMB - KEEP_FOR_PC_MB;
  const maxDisk = Math.min(MAX_DISK_MB, details.diskMB);
  const [draft, setDraft] = useState({
    name: details.hostname,
    cpus: String(Math.min(2, details.cpus)),
    memoryMB: String(Math.min(4096, maxMemory)),
    diskMB: String(Math.min(10240, maxDisk)),
    portCount: "10",
  });
  const [error, setError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);
  const set = (field: keyof typeof draft) => (value: string) => setDraft({ ...draft, [field]: value });

  const approve = async () => {
    setIsSaving(true);
    setError(null);
    try {
      await apiPost(`/api/node-pairing/${encodeURIComponent(details.userCode)}/approve`, {
        name: draft.name,
        cpus: Number(draft.cpus),
        memoryMB: Number(draft.memoryMB),
        diskMB: Number(draft.diskMB),
        portCount: Number(draft.portCount),
      });
      onApproved();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Approval failed.");
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <>
      <p className="mb-4">
        <strong>{details.hostname}</strong> wants to join your account: {details.cpus} CPU cores,{" "}
        {Math.round(details.memoryMB / 1024)} GB memory. Only approve it if this is your PC. Your game servers run on
        it, and only you can rent on it.
      </p>
      <div className="grid gap-x-6 md:grid-cols-2">
        <TextField id="pair-name" label="Name" value={draft.name} onChange={set("name")} />
        <TextField id="pair-cpus" label="CPU cores to share" type="number" value={draft.cpus}
          onChange={set("cpus")} hint={`1 to ${details.cpus}`} />
        <TextField id="pair-memory" label="Memory to share (MB)" type="number" value={draft.memoryMB}
          onChange={set("memoryMB")} hint={`2048 to ${maxMemory}; the PC keeps the rest`} />
        <TextField id="pair-disk" label="Disk to share (MB)" type="number" value={draft.diskMB}
          onChange={set("diskMB")} hint={`1024 to ${maxDisk}`} />
        <TextField id="pair-ports" label="Public ports" type="number" value={draft.portCount}
          onChange={set("portCount")} hint={`1 to ${MAX_PORTS}; each server uses at least one`} />
      </div>
      <footer className="mt-2 flex flex-wrap items-center justify-end gap-3">
        {error ? (
          <span className="chip chip-err mr-auto">
            <span className="chip-dot" />
            {error}
          </span>
        ) : null}
        <button type="button" className="btn btn-red" disabled={isSaving} onClick={() => void approve()}>
          {isSaving ? "Approving…" : "Approve this PC"}
        </button>
      </footer>
    </>
  );
}
