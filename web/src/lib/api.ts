/**
 * Same-origin calls to the ASP.NET host. The session cookie rides along
 * automatically; X-CSRF is the header the server requires on every /api call.
 */

export class UnauthenticatedError extends Error {}

export function apiGet<T>(path: string): Promise<T> {
  return request<T>(path);
}

export function apiPost<T>(path: string, body: unknown): Promise<T> {
  return request<T>(path, { method: "POST", body: JSON.stringify(body) });
}

export function apiPatch<T>(path: string, body: unknown): Promise<T> {
  return request<T>(path, { method: "PATCH", body: JSON.stringify(body) });
}

export function apiDelete(path: string): Promise<void> {
  return request<void>(path, { method: "DELETE" });
}

/** For fire-and-forget loads: an expired session restarts the app at the sign-in page. */
export function handleBackgroundError(err: unknown): void {
  if (err instanceof UnauthenticatedError) {
    window.location.reload();
    return;
  }
  console.error(err);
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(path, {
    ...init,
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
      "X-CSRF": "1",
    },
  });
  if (res.status === 401) throw new UnauthenticatedError("session expired");
  if (!res.ok) throw new Error(await readErrorMessage(res));
  if (res.status === 204) return undefined as T;
  return (await res.json()) as T;
}

/** ASP.NET answers with ProblemDetails, a bare JSON string, or nothing. */
async function readErrorMessage(res: Response): Promise<string> {
  const fallback = `request failed (${res.status})`;
  const body = await res.text();
  try {
    const parsed: unknown = JSON.parse(body);
    if (typeof parsed === "string") return parsed;
    const problem = parsed as { detail?: string; title?: string };
    return problem.detail ?? problem.title ?? fallback;
  } catch {
    return body || fallback;
  }
}
