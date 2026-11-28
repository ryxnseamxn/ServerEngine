import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faDragon } from "@fortawesome/free-solid-svg-icons";

export function SpinUpBox({ onNewRental }: { onNewRental: () => void }) {
  return (
    <section className="box">
      <header>
        <h3>Spin one up</h3>
      </header>
      <button type="button" className="btn btn-red btn-large w-full" onClick={onNewRental}>
        <FontAwesomeIcon icon={faDragon} />
        New Rental
      </button>
      <p className="mt-3 text-sm">
        Pick a game template and a node; the API reserves the next free port and
        hands it to the Pelican panel.
      </p>
    </section>
  );
}
