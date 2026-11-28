import { useCallback, useEffect, useState } from "react";
import { apiDelete, apiGet, apiPatch, apiPost, handleBackgroundError } from "../lib/api";

/** A REST collection at `path` (GET list, POST, PATCH /id, DELETE /id), reloaded after every write. */
export function useCrudList<T extends { id: number }>(path: string) {
  const [items, setItems] = useState<T[] | null>(null);

  const reload = useCallback(async () => {
    setItems(await apiGet<T[]>(path));
  }, [path]);

  useEffect(() => {
    reload().catch(handleBackgroundError);
  }, [reload]);

  const create = useCallback(
    async (body: unknown) => {
      await apiPost(path, body);
      await reload();
    },
    [path, reload],
  );

  const update = useCallback(
    async (id: number, body: unknown) => {
      await apiPatch(`${path}/${id}`, body);
      await reload();
    },
    [path, reload],
  );

  const remove = useCallback(
    async (id: number) => {
      await apiDelete(`${path}/${id}`);
      await reload();
    },
    [path, reload],
  );

  return { items, create, update, remove };
}
