import { FramedRental } from "../../lib/framing";

export function RecentActivity({ rentals }: { rentals: FramedRental[] }) {
  return (
    <section className="box">
      <header>
        <h3>Recent activity</h3>
      </header>
      {rentals.length === 0 ? (
        <p className="text-sm">Nothing yet — create your first server.</p>
      ) : (
        <ul className="dates">
          {rentals.map((r) => <ActivityItem key={r.id} rental={r} />)}
        </ul>
      )}
    </section>
  );
}

function ActivityItem({ rental }: { rental: FramedRental }) {
  const created = new Date(rental.createdAt);
  const month = created.toLocaleDateString(undefined, { month: "short" });
  return (
    <li>
      <span className="date">
        {month} <strong>{created.getDate()}</strong>
      </span>
      <h3>{rental.template.name}</h3>
      <p>
        {rental.statusLabel.toLowerCase()} · {rental.node.name}
        {rental.address ? ` · ${rental.address}` : ""}
      </p>
    </li>
  );
}
