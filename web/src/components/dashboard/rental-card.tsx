import { ControlAction, FramedRental } from "../../lib/framing";
import { StatusChip } from "../common/status-chip";

const ACTION_BUTTONS: Record<ControlAction, { label: string; tone: string }> = {
  stop: { label: "Stop", tone: "btn-secondary" },
  start: { label: "Start", tone: "btn-secondary" },
  delete: { label: "Delete", tone: "btn-danger" },
};

/** One server as a row: what it is, where players reach it, and what can be done to it. */
export function RentalCard({
  rental,
  isBusy,
  onAction,
  showNode = false,
}: {
  rental: FramedRental;
  isBusy: boolean;
  onAction: (id: number, action: ControlAction) => void;
  /** Rows outside a PC's own list name the node they run on. */
  showNode?: boolean;
}) {
  const { template, node } = rental;
  return (
    <li className="server">
      <div className="min-w-0">
        <div className="flex flex-wrap items-center gap-2">
          <span className="server-name">{template.name}</span>
          <StatusChip tone={rental.statusTone} label={rental.statusLabel} />
        </div>
        <div className="server-detail">
          {template.game}, {template.memoryMB / 1024} GB RAM, {template.diskMB / 1024} GB disk
          {rental.pelicanServerId ? `, server #${rental.pelicanServerId}` : ""}
        </div>
      </div>

      <div className="min-w-0">
        {rental.address ? <div className="font-semibold tabular-nums">{rental.address}</div> : null}
        <div className="server-detail">
          {showNode ? `${node.name}, ` : ""}created {rental.createdRelative}, updated {rental.updatedRelative}
        </div>
      </div>

      <div className="server-actions">
        {rental.allowedActions.length > 0 ? (
          rental.allowedActions.map((action) => {
            const button = ACTION_BUTTONS[action];
            return (
              <button
                key={action}
                type="button"
                className={`btn ${button.tone} btn-sm`}
                disabled={isBusy}
                onClick={() => onAction(rental.id, action)}
              >
                {button.label}
              </button>
            );
          })
        ) : (
          <span className="server-detail">No actions available.</span>
        )}
      </div>

      {rental.error ? <p className="server-error alert alert-err">{rental.error}</p> : null}
    </li>
  );
}
