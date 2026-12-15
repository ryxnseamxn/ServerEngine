import { ReactNode } from "react";
import { ControlAction, FramedRental } from "../../lib/framing";
import { RentalCard } from "./rental-card";

/**
 * The servers section: the live-view note, the last action's error, the PCs (children) with their own servers,
 * then servers on nodes that aren't one of the user's PCs.
 */
export function ServerList({
  rentals,
  hasAnyServers,
  busyIds,
  notice,
  onAction,
  children,
}: {
  /** Servers on nodes outside the user's PCs. */
  rentals: FramedRental[];
  hasAnyServers: boolean;
  busyIds: ReadonlySet<number>;
  notice: string | null;
  onAction: (id: number, action: ControlAction) => void;
  children: ReactNode;
}) {
  return (
    <section aria-labelledby="servers-title">
      <header className="mb-4">
        <h2 id="servers-title" className="section-title">Your servers</h2>
        <p className="empty">Live view: statuses refresh automatically as jobs run against the panel.</p>
      </header>

      {notice ? <p className="alert alert-err mb-4" role="alert">{notice}</p> : null}

      {hasAnyServers ? null : (
        <p className="empty mb-4">No servers yet. Hit &ldquo;New rental&rdquo; to provision your first game server against the node pool.</p>
      )}

      {children}

      {rentals.length > 0 ? (
        <section className="panel mt-6" aria-labelledby="other-servers-title">
          <h3 id="other-servers-title" className="section-title">Other servers</h3>
          <ul className="server-list">
            {rentals.map((r) => (
              <RentalCard key={r.id} rental={r} isBusy={busyIds.has(r.id)} onAction={onAction} showNode />
            ))}
          </ul>
        </section>
      ) : null}
    </section>
  );
}
