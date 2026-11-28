import { useCrudList } from "../../hooks/use-crud-list";
import { EMPTY_NODE_DRAFT, nodeRequest, nodeToDraft } from "../../lib/catalog-drafts";
import { Node } from "../../lib/framing";
import { CatalogSection, Column } from "./catalog-section";
import { StatusChip } from "../common/status-chip";
import { NodeForm } from "./node-form";

const COLUMNS: Column<Node>[] = [
  { header: "Name", cell: (n) => <strong className="text-ink">{n.name}</strong> },
  {
    header: "Pelican node",
    cell: (n) => (n.pelicanNodeId === null ? <StatusChip tone="err" label="Not linked" /> : `#${n.pelicanNodeId}`),
  },
  { header: "Pool", cell: (n) => n.pool },
  { header: "State", cell: (n) => n.state },
  { header: "Capacity", cell: (n) => `${n.memoryMB} MB · ${n.diskMB} MB disk · ${n.cpuPercent}% CPU` },
];

export function NodeAdmin() {
  const nodes = useCrudList<Node>("/api/nodes");

  return (
    <CatalogSection
      title="Nodes"
      items={nodes.items}
      columns={COLUMNS}
      labelOf={(n) => n.name}
      onDelete={nodes.remove}
      renderEditor={(node, close) => (
        <NodeForm
          initial={node ? nodeToDraft(node) : EMPTY_NODE_DRAFT}
          submitLabel={node ? "Save" : "Create"}
          onCancel={close}
          onSubmit={async (draft) => {
            const body = nodeRequest(draft);
            await (node ? nodes.update(node.id, body) : nodes.create(body));
            close();
          }}
        />
      )}
    />
  );
}
