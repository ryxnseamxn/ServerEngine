import { SystemStatus } from "../../lib/framing";
import { StatusChip } from "../common/status-chip";

export function SystemBox({ system }: { system: SystemStatus | null }) {
  return (
    <section className="box">
      <header>
        <h3>System</h3>
      </header>
      <ul className="divided">
        <li>
          <span className="text-sm font-bold text-ink">Mode</span>
          <span className="float-right">
            <ModeChip system={system} />
          </span>
        </li>
      </ul>
      {system?.mode === "dry-run" ? (
        <p className="mt-4 border-l-4 border-warn/50 bg-warn/10 p-2 text-sm">
          Demo mode: servers are synthesized, nothing reaches Pelican.
        </p>
      ) : null}
    </section>
  );
}

function ModeChip({ system }: { system: SystemStatus | null }) {
  if (!system) return <StatusChip tone="muted" label="…" />;
  return system.mode === "real"
    ? <StatusChip tone="ok" label="Real" />
    : <StatusChip tone="warn" label="Dry-run" />;
}
