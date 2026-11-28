import { StatusTone } from "../../lib/framing";

const TONE_CLASS: Record<StatusTone, string> = {
  ok: "chip-ok",
  warn: "chip-warn",
  err: "chip-err",
  muted: "chip-muted",
};

export function StatusChip({ tone, label }: { tone: StatusTone; label: string }) {
  return (
    <span className={`chip ${TONE_CLASS[tone]}`}>
      <span className="chip-dot" />
      {label}
    </span>
  );
}
