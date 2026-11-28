import { useCrudList } from "../../hooks/use-crud-list";
import { EMPTY_TEMPLATE_DRAFT, templateRequest, templateToDraft } from "../../lib/catalog-drafts";
import { Template } from "../../lib/framing";
import { CatalogSection, Column } from "./catalog-section";
import { StatusChip } from "../common/status-chip";
import { TemplateForm } from "./template-form";

const COLUMNS: Column<Template>[] = [
  { header: "Name", cell: (t) => <strong className="text-ink">{t.name}</strong> },
  { header: "Game", cell: (t) => t.game },
  { header: "Egg", cell: (t) => `#${t.pelicanEggId}` },
  { header: "Resources", cell: (t) => `${t.memoryMB} MB · ${t.diskMB} MB disk · ${t.cpuPercent}% CPU` },
  {
    header: "Status",
    cell: (t) => (t.isActive ? <StatusChip tone="ok" label="Active" /> : <StatusChip tone="muted" label="Inactive" />),
  },
];

export function TemplateAdmin() {
  const templates = useCrudList<Template>("/api/templates");

  return (
    <CatalogSection
      title="Game templates"
      items={templates.items}
      columns={COLUMNS}
      labelOf={(t) => t.name}
      onDelete={templates.remove}
      renderEditor={(template, close) => (
        <TemplateForm
          initial={template ? templateToDraft(template) : EMPTY_TEMPLATE_DRAFT}
          submitLabel={template ? "Save" : "Create"}
          onCancel={close}
          onSubmit={async (draft) => {
            const body = templateRequest(draft);
            await (template ? templates.update(template.id, body) : templates.create(body));
            close();
          }}
        />
      )}
    />
  );
}
