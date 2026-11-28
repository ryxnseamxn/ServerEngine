import { useState } from "react";
import { NodeDraft } from "../../lib/catalog-drafts";
import { TextField } from "../common/form-fields";
import { EditorActions } from "../common/editor-actions";

export function NodeForm({
  initial,
  submitLabel,
  onSubmit,
  onCancel,
}: {
  initial: NodeDraft;
  submitLabel: string;
  onSubmit: (draft: NodeDraft) => Promise<void>;
  onCancel: () => void;
}) {
  const [draft, setDraft] = useState(initial);
  const set = (field: keyof NodeDraft) => (value: string) => setDraft({ ...draft, [field]: value });

  return (
    <div className="grid gap-x-6 md:grid-cols-2">
      <TextField id="node-name" label="Name" value={draft.name} onChange={set("name")} />
      <TextField id="node-pelican" label="Pelican node ID" type="number" value={draft.pelicanNodeId}
        onChange={set("pelicanNodeId")} hint="From the panel's Nodes page; required to provision." />
      <TextField id="node-pool" label="Pool" value={draft.pool} onChange={set("pool")} />
      <TextField id="node-state" label="State" value={draft.state} onChange={set("state")}
        hint="e.g. available, draining" />
      <TextField id="node-memory" label="Memory (MB)" type="number" value={draft.memoryMB} onChange={set("memoryMB")} />
      <TextField id="node-disk" label="Disk (MB)" type="number" value={draft.diskMB} onChange={set("diskMB")} />
      <TextField id="node-cpu" label="CPU (%)" type="number" value={draft.cpuPercent} onChange={set("cpuPercent")} />
      <div className="md:col-span-2">
        <EditorActions submitLabel={submitLabel} onSubmit={() => onSubmit(draft)} onCancel={onCancel} />
      </div>
    </div>
  );
}
