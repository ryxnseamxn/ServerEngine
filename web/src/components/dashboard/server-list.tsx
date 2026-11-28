import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faCube } from "@fortawesome/free-solid-svg-icons";
import { ControlAction, FramedRental } from "../../lib/framing";
import { RentalCard } from "./rental-card";

export function ServerList({
  rentals,
  busyIds,
  notice,
  onAction,
}: {
  rentals: FramedRental[];
  busyIds: ReadonlySet<number>;
  notice: string | null;
  onAction: (id: number, action: ControlAction) => void;
}) {
  return (
    <>
      <header className="major">
        <h2>Your servers</h2>
        <p>Live view — statuses refresh automatically as jobs run against the panel.</p>
      </header>

      {notice ? (
        <div className="chip chip-err mb-6">
          <span className="chip-dot" />
          {notice}
        </div>
      ) : null}

      {rentals.length === 0 ? (
        <section className="box text-center">
          <FontAwesomeIcon icon={faCube} className="text-4xl text-hairline2" />
          <h3 className="mt-3">No servers yet</h3>
          <p>Hit &ldquo;New Rental&rdquo; to provision your first game server against the node pool.</p>
        </section>
      ) : (
        <div className="grid gap-10 md:grid-cols-2">
          {rentals.map((r) => (
            <RentalCard key={r.id} rental={r} isBusy={busyIds.has(r.id)} onAction={onAction} />
          ))}
        </div>
      )}
    </>
  );
}
