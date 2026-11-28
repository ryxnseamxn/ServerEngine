import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import {
  IconDefinition,
  faCube,
  faPlay,
  faServer,
  faStop,
  faTrashCan,
} from "@fortawesome/free-solid-svg-icons";
import { ControlAction, FramedRental } from "../../lib/framing";
import { StatusChip } from "../common/status-chip";

const ACTION_BUTTONS: Record<ControlAction, { label: string; icon: IconDefinition; tone: string }> = {
  stop: { label: "Stop", icon: faStop, tone: "btn-alt" },
  start: { label: "Start", icon: faPlay, tone: "btn-alt" },
  delete: { label: "Delete", icon: faTrashCan, tone: "btn-red" },
};

export function RentalCard({
  rental,
  isBusy,
  onAction,
}: {
  rental: FramedRental;
  isBusy: boolean;
  onAction: (id: number, action: ControlAction) => void;
}) {
  const { template, node } = rental;
  return (
    <section className="box">
      <header className="flex items-start justify-between gap-3">
        <h3 className="text-lg">{template.name}</h3>
        <StatusChip tone={rental.statusTone} label={rental.statusLabel} />
      </header>

      <ul className="mb-4 mt-2 list-none space-y-1 text-sm">
        <li>
          <FontAwesomeIcon icon={faCube} className="mr-2 text-accent" />
          {template.game} · {template.memoryMB / 1024}GB RAM · {template.diskMB / 1024}GB disk
        </li>
        <li>
          <FontAwesomeIcon icon={faServer} className="mr-2 text-accent" />
          {node.name}
          {rental.address ? ` · ${rental.address}` : ""}
          {rental.pelicanServerId ? ` · server #${rental.pelicanServerId}` : ""}
        </li>
        <li className="text-bodytext">Created {rental.createdRelative}</li>
      </ul>

      {rental.error ? (
        <p className="mb-3 border-l-4 border-accent bg-accent/5 p-2 text-sm text-accent">{rental.error}</p>
      ) : (
        <p className="mb-3 border-l-4 border-hairline bg-mainbg p-2 text-sm text-bodytext">
          Updated {rental.updatedRelative}
        </p>
      )}

      <footer>
        {rental.allowedActions.length > 0 ? (
          <div className="flex flex-wrap gap-2">
            {rental.allowedActions.map((action) => {
              const button = ACTION_BUTTONS[action];
              return (
                <button
                  key={action}
                  type="button"
                  className={`btn ${button.tone} btn-sm`}
                  disabled={isBusy}
                  onClick={() => onAction(rental.id, action)}
                >
                  <FontAwesomeIcon icon={button.icon} /> {button.label}
                </button>
              );
            })}
          </div>
        ) : (
          <p className="text-sm italic text-bodytext">No actions available.</p>
        )}
      </footer>
    </section>
  );
}
