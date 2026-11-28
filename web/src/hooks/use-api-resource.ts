import { useEffect, useState } from "react";
import { apiGet, handleBackgroundError } from "../lib/api";

/** Loads a GET endpoint once on mount; null until it arrives. */
export function useApiResource<T>(path: string): T | null {
  const [data, setData] = useState<T | null>(null);

  useEffect(() => {
    let isCancelled = false;
    apiGet<T>(path).then((value) => {
      if (!isCancelled) setData(value);
    }, handleBackgroundError);
    return () => {
      isCancelled = true;
    };
  }, [path]);

  return data;
}
