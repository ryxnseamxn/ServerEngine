import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { IconDefinition, faBolt, faServer, faStar } from "@fortawesome/free-solid-svg-icons";

export function StatsRow({
  activeCount,
  templateCount,
  nodeCount,
}: {
  activeCount: number;
  templateCount: number;
  nodeCount: number;
}) {
  return (
    <section id="intro" className="grid gap-10 md:grid-cols-3">
      <Stat icon={faBolt} iconStyle="solid" title="Active servers" value={activeCount} />
      <Stat icon={faStar} iconStyle="alt" title="Game templates" value={templateCount} />
      <Stat icon={faServer} iconStyle="alt2" title="Nodes online" value={nodeCount} />
    </section>
  );
}

function Stat({
  icon,
  iconStyle,
  title,
  value,
}: {
  icon: IconDefinition;
  iconStyle: "solid" | "alt" | "alt2";
  title: string;
  value: number;
}) {
  return (
    <section className="box text-center">
      <span className={`icon-featured ${iconStyle}`}>
        <FontAwesomeIcon icon={icon} />
      </span>
      <header>
        <h3>{title}</h3>
      </header>
      <p className="text-5xl font-bold text-ink">{value}</p>
    </section>
  );
}
