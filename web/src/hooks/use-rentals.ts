import { useCallback, useEffect, useState } from "react";
import { apiGet, apiPost, handleBackgroundError } from "../lib/api";
import { ApiRental, ControlAction, FramedRental, frameRental } from "../lib/framing";

const POLL_MS = 4000;

/** The signed-in user's rentals, polled so statuses follow the job processor. */
export function useRentals() {
  const [rentals, setRentals] = useState<FramedRental[]>([]);
  const [busyIds, setBusyIds] = useState<ReadonlySet<number>>(new Set());
  const [notice, setNotice] = useState<string | null>(null);

  const refresh = useCallback(async () => {
    const list = await apiGet<ApiRental[]>("/api/rentals");
    setRentals(list.map(frameRental));
  }, []);

  useEffect(() => {
    const poll = () => refresh().catch(handleBackgroundError);
    poll();
    const timer = setInterval(poll, POLL_MS);
    return () => clearInterval(timer);
  }, [refresh]);

  const runAction = useCallback(
    async (id: number, action: ControlAction) => {
      setBusyIds((prev) => new Set(prev).add(id));
      setNotice(null);
      try {
        await apiPost(`/api/rentals/${id}/actions`, { action });
        await refresh();
      } catch (err) {
        setNotice(err instanceof Error ? err.message : "Action failed.");
      } finally {
        setBusyIds((prev) => withoutId(prev, id));
      }
    },
    [refresh],
  );

  const create = useCallback(
    async (templateId: number, nodeId: number, acceptEula: boolean) => {
      await apiPost("/api/rentals", { templateId, nodeId, acceptEula });
      await refresh();
    },
    [refresh],
  );

  return { rentals, busyIds, notice, runAction, create };
}

function withoutId(ids: ReadonlySet<number>, id: number): Set<number> {
  const next = new Set(ids);
  next.delete(id);
  return next;
}
