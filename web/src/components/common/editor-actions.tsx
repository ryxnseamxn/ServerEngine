import { useState } from "react";

/** Save/Cancel row for an editor form; shows the save error inline. */
export function EditorActions({
  submitLabel,
  onSubmit,
  onCancel,
}: {
  submitLabel: string;
  onSubmit: () => Promise<void>;
  onCancel: () => void;
}) {
  const [error, setError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  const save = async () => {
    setIsSaving(true);
    setError(null);
    try {
      await onSubmit();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Save failed.");
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <footer className="mt-2 flex flex-wrap items-center justify-end gap-3">
      {error ? (
        <span className="chip chip-err mr-auto">
          <span className="chip-dot" />
          {error}
        </span>
      ) : null}
      <button type="button" className="btn btn-alt" onClick={onCancel}>
        Cancel
      </button>
      <button type="button" className="btn btn-red" disabled={isSaving} onClick={() => void save()}>
        {isSaving ? "Saving…" : submitLabel}
      </button>
    </footer>
  );
}
