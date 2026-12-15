import { useState } from "react";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faXmark } from "@fortawesome/free-solid-svg-icons";
import { Node, Template } from "../../lib/framing";

export function CreateModal({
  isOpen,
  templates,
  nodes,
  onClose,
  onCreate,
}: {
  isOpen: boolean;
  templates: Template[] | null;
  nodes: Node[] | null;
  onClose: () => void;
  onCreate: (templateId: number, nodeId: number, acceptEula: boolean) => Promise<void>;
}) {
  const [templateId, setTemplateId] = useState<number | null>(null);
  const [nodeId, setNodeId] = useState<number | null>(null);
  const [isEulaAccepted, setIsEulaAccepted] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  if (!isOpen) return null;

  // Default to the first option (the first online node) until the user picks one.
  const selectedTemplate = templates?.find((t) => t.id === templateId) ?? templates?.[0];
  const selectedNode = nodes?.find((n) => n.id === nodeId) ?? nodes?.find((n) => n.isOnline);
  const isEulaMissing = Boolean(selectedTemplate?.requiresEula) && !isEulaAccepted;

  const chooseTemplate = (id: number) => {
    setTemplateId(id);
    setIsEulaAccepted(false);
  };

  const submit = async () => {
    if (!selectedTemplate || !selectedNode) {
      setError("Choose a template and a node.");
      return;
    }
    setIsSubmitting(true);
    setError(null);
    try {
      await onCreate(selectedTemplate.id, selectedNode.id, isEulaAccepted);
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Create failed.");
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="scrim" role="dialog" aria-modal="true" aria-labelledby="create-title" onClick={onClose}>
      <div className="panel panel-feature w-full max-w-lg" onClick={(e) => e.stopPropagation()}>
        <header className="panel-head">
          <h2 id="create-title" className="section-title">Create a rental</h2>
          <button type="button" onClick={onClose} className="btn btn-secondary btn-icon" aria-label="Close">
            <FontAwesomeIcon icon={faXmark} />
          </button>
        </header>

        {error ? <p className="alert alert-err mb-4" role="alert">{error}</p> : null}

        <div className="field">
          <label htmlFor="rental-template">Template</label>
          <select
            id="rental-template"
            value={selectedTemplate?.id ?? ""}
            onChange={(e) => chooseTemplate(Number(e.target.value))}
          >
            {templates === null ? <option value="">Loading…</option> : null}
            {templates?.length === 0 ? <option value="">No active templates</option> : null}
            {templates?.map((t) => (
              <option key={t.id} value={t.id}>
                {t.name} ({t.game}, {t.memoryMB / 1024} GB RAM, {t.diskMB / 1024} GB disk)
              </option>
            ))}
          </select>
          {selectedTemplate ? (
            <span className="hint">
              Egg #{selectedTemplate.pelicanEggId} on the Pelican panel, {selectedTemplate.cpuPercent}% CPU.
            </span>
          ) : null}
        </div>

        <div className="field">
          <label htmlFor="rental-node">Node</label>
          <select
            id="rental-node"
            value={selectedNode?.id ?? ""}
            onChange={(e) => setNodeId(Number(e.target.value))}
          >
            {nodes === null ? <option value="">Loading…</option> : null}
            {nodes?.length === 0 ? <option value="">No nodes</option> : null}
            {nodes?.map((n) => (
              <option key={n.id} value={n.id} disabled={!n.isOnline}>
                {n.name}{n.pool ? ` (${n.pool})` : ""}, {n.isOnline ? n.state : "offline"}
              </option>
            ))}
          </select>
          <span className="hint">The allocation is chosen automatically from the node&apos;s free ports.</span>
        </div>

        {selectedTemplate?.requiresEula ? (
          <label className="check">
            <input
              type="checkbox"
              checked={isEulaAccepted}
              onChange={(e) => setIsEulaAccepted(e.target.checked)}
            />
            <span>
              I accept the{" "}
              <a href="https://www.minecraft.net/eula" target="_blank" rel="noreferrer">
                Minecraft EULA
              </a>
            </span>
          </label>
        ) : null}

        <footer className="mt-6 flex justify-end gap-3">
          <button type="button" className="btn btn-secondary" onClick={onClose}>
            Cancel
          </button>
          <button
            type="button"
            className="btn btn-primary"
            disabled={isSubmitting || !selectedTemplate || !selectedNode || isEulaMissing}
            onClick={() => void submit()}
          >
            {isSubmitting ? "Creating…" : "Provision"}
          </button>
        </footer>
      </div>
    </div>
  );
}
