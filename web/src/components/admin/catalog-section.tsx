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
    <section className="panel mb-8">
      <header className="panel-head">
        <h2 className="section-title">{title}</h2>
        <button type="button" className="btn btn-secondary btn-sm" onClick={() => setEditing({ kind: "create" })}>
          <FontAwesomeIcon icon={faPlus} /> Add
        </button>
      </header>

      {editing.kind !== "closed" ? (
        <div className="mb-6 rounded-[var(--radius-control)] border border-rule bg-paper p-5">
          <h3 className="section-title mb-4">{editing.kind === "create" ? `New ${title.toLowerCase()}` : `Edit ${labelOf(editing.item)}`}</h3>
          {/* key remounts the form so its draft resets when switching items */}
          <div key={editing.kind === "edit" ? editing.item.id : "new"}>
            {renderEditor(editing.kind === "edit" ? editing.item : null, close)}
          </div>
        </div>
      ) : null}

      {notice ? <p className="alert alert-err mb-4" role="alert">{notice}</p> : null}

      <div className="overflow-x-auto">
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
  if (items === null) return <p className="empty">Loading…</p>;
  if (items.length === 0) return <p className="empty">None yet.</p>;

  return (
    <table className="table">
      <thead>
        <tr>
          {columns.map((c) => <th key={c.header} scope="col">{c.header}</th>)}
          <th scope="col"><span className="visually-hidden">Actions</span></th>
        </tr>
      </thead>
      <tbody>
        {items.map((item) => (
          <tr key={item.id}>
            {columns.map((c) => <td key={c.header} data-label={c.header}>{c.cell(item)}</td>)}
            <td className="whitespace-nowrap text-right" data-label="Actions">
              <button type="button" className="btn btn-secondary btn-icon mr-2" onClick={() => onEdit(item)} aria-label="Edit">
                <FontAwesomeIcon icon={faPen} />
              </button>
              <button type="button" className="btn btn-danger btn-icon" onClick={() => onDelete(item)} aria-label="Delete">
                <FontAwesomeIcon icon={faTrashCan} />
              </button>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}
