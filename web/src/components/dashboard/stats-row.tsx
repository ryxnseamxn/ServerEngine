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
    <dl id="intro" className="stats">
      <Stat title="Active servers" value={activeCount} />
      <Stat title="Game templates" value={templateCount} />
      <Stat title="Nodes online" value={nodeCount} />
    </dl>
  );
}

function Stat({ title, value }: { title: string; value: number }) {
  return (
    <div className="stat">
      <dt>{title}</dt>
      <dd>{value}</dd>
    </div>
  );
}
