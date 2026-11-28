import { ReactNode, useState } from "react";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faPen, faPlus, faTrashCan } from "@fortawesome/free-solid-svg-icons";

export type Column<T> = { header: string; cell: (item: T) => ReactNode };

type Editing<T> = { kind: "closed" } | { kind: "create" } | { kind: "edit"; item: T };

/** A titled admin table with an add/edit panel and confirmed deletes. */
export function CatalogSection<T extends { id: number }>({
  title,
  items,
  columns,
  labelOf,
  renderEditor,
  onDelete,
}: {
  title: string;
  items: T[] | null;
  columns: Column<T>[];
  labelOf: (item: T) => string;
  renderEditor: (item: T | null, close: () => void) => ReactNode;
  onDelete: (id: number) => Promise<void>;
}) {
  const [editing, setEditing] = useState<Editing<T>>({ kind: "closed" });
  const [notice, setNotice] = useState<string | null>(null);
  const close = () => setEditing({ kind: "closed" });

  const confirmDelete = async (item: T) => {
    if (!window.confirm(`Delete "${labelOf(item)}"?`)) return;
    setNotice(null);
    try {
      await onDelete(item.id);
    } catch (err) {
      setNotice(err instanceof Error ? err.message : "Delete failed.");
    }
  };

  return (
    <section className="mb-12">
      <header className="major flex items-end justify-between">
        <h2>{title}</h2>
        <button type="button" className="btn btn-red btn-sm mb-1" onClick={() => setEditing({ kind: "create" })}>
          <FontAwesomeIcon icon={faPlus} /> Add
        </button>
      </header>

      {editing.kind !== "closed" ? (
        <div className="box mb-6">
          <h3 className="mb-4">{editing.kind === "create" ? `New ${title.toLowerCase()}` : `Edit ${labelOf(editing.item)}`}</h3>
          {/* key remounts the form so its draft resets when switching items */}
          <div key={editing.kind === "edit" ? editing.item.id : "new"}>
            {renderEditor(editing.kind === "edit" ? editing.item : null, close)}
          </div>
        </div>
      ) : null}

      {notice ? (
        <div className="chip chip-err mb-4">
          <span className="chip-dot" />
          {notice}
        </div>
      ) : null}

      <div className="box overflow-x-auto">
        <CatalogTable
          items={items}
          columns={columns}
          onEdit={(item) => setEditing({ kind: "edit", item })}
          onDelete={(item) => void confirmDelete(item)}
        />
      </div>
    </section>
  );
}

function CatalogTable<T extends { id: number }>({
  items,
  columns,
  onEdit,
  onDelete,
}: {
  items: T[] | null;
  columns: Column<T>[];
  onEdit: (item: T) => void;
  onDelete: (item: T) => void;
}) {
  if (items === null) return <p className="text-sm">Loading…</p>;
  if (items.length === 0) return <p className="text-sm">None yet.</p>;

  return (
    <table className="w-full text-left text-sm">
      <thead>
        <tr className="border-b border-hairline text-ink">
          {columns.map((c) => <th key={c.header} className="py-2 pr-4">{c.header}</th>)}
          <th className="py-2" />
        </tr>
      </thead>
      <tbody>
        {items.map((item) => (
          <tr key={item.id} className="border-b border-hairline last:border-0">
            {columns.map((c) => <td key={c.header} className="py-2 pr-4 align-top">{c.cell(item)}</td>)}
            <td className="whitespace-nowrap py-2 text-right">
              <button type="button" className="btn btn-alt btn-sm mr-2" onClick={() => onEdit(item)} aria-label="Edit">
                <FontAwesomeIcon icon={faPen} className="!mr-0" />
              </button>
              <button type="button" className="btn btn-red btn-sm" onClick={() => onDelete(item)} aria-label="Delete">
                <FontAwesomeIcon icon={faTrashCan} className="!mr-0" />
              </button>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}
