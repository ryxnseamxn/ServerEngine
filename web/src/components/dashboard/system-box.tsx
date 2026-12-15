import { SystemStatus } from "../../lib/framing";

/** The mode is in the banner; this only speaks up in demo mode, to say nothing is real. */
export function SystemBox({ system }: { system: SystemStatus | null }) {
  if (system?.mode !== "dry-run") return null;
  return (
    <p className="alert alert-warn mb-6">Demo mode: servers are synthesized, nothing reaches Pelican.</p>
  );
}
