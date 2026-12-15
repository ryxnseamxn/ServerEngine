/** Shapes returned by the provisioner API (System.Text.Json camelCase) and their view models. */

export type SystemStatus = {
  mode: "dry-run" | "real";
};

export type Profile = {
  name: string;
  email: string | null;
  isAdmin: boolean;
};

export type Template = {
  id: number;
  name: string;
  game: string;
  pelicanEggId: number;
  dockerImage: string;
  startup: string | null;
  env: Record<string, string>;
  memoryMB: number;
  diskMB: number;
  cpuPercent: number;
  isActive: boolean;
  requiresEula: boolean;
};

export type Node = {
  id: number;
  name: string;
  pool: string;
  pelicanNodeId: number | null;
  state: string;
  memoryMB: number;
  diskMB: number;
  cpuPercent: number;
  /** A PC its owner paired; the API only ever returns the caller's own. */
  isPaired: boolean;
  /** The heartbeat reached it recently; operator nodes are always online. */
  isOnline: boolean;
  lastSeenAt: string | null;
};

/** A PC waiting for its owner's approval (device-code pairing). */
export type PairingDetails = {
  userCode: string;
  hostname: string;
  cpus: number;
  memoryMB: number;
  diskMB: number;
  expiresAt: string;
  approved: boolean;
};

export type ApiRental = {
  id: number;
  template: Template;
  node: Node;
  status: string;
  pelicanServerId: number | null;
  address: string | null;
  error: string | null;
  createdAt: string;
  updatedAt: string;
};

export type ControlAction = "stop" | "start" | "delete";

export type StatusTone = "ok" | "warn" | "err" | "muted";

export type FramedRental = ApiRental & {
  statusLabel: string;
  statusTone: StatusTone;
  createdRelative: string;
  updatedRelative: string;
  allowedActions: ControlAction[];
};

const STATUS_LABEL: Record<string, string> = {
  Provisioning: "Provisioning…",
  Deleting: "Deleting…",
};

const STATUS_TONE: Record<string, StatusTone> = {
  Queued: "warn",
  Provisioning: "warn",
  Running: "ok",
  Stopped: "muted",
  Deleting: "warn",
  Deleted: "muted",
  Error: "err",
};

const ACTIONS: Record<string, ControlAction[]> = {
  Running: ["stop", "delete"],
  Stopped: ["start", "delete"],
  Error: ["delete"],
};

export function frameRental(r: ApiRental): FramedRental {
  return {
    ...r,
    statusLabel: STATUS_LABEL[r.status] ?? r.status,
    statusTone: STATUS_TONE[r.status] ?? "muted",
    createdRelative: relativeTime(r.createdAt),
    updatedRelative: relativeTime(r.updatedAt),
    allowedActions: ACTIONS[r.status] ?? [],
  };
}

export function relativeTime(iso: string): string {
  const then = new Date(iso).getTime();
  if (Number.isNaN(then)) return "";
  const abs = Math.abs(Math.round((then - Date.now()) / 1000));
  if (abs < 5) return "just now";
  if (abs < 60) return `${abs}s ago`;
  if (abs < 3600) return `${Math.round(abs / 60)}m ago`;
  if (abs < 86400) return `${Math.round(abs / 3600)}h ago`;
  if (abs < 7 * 86400) return `${Math.round(abs / 86400)}d ago`;
  return new Date(iso).toLocaleDateString();
}
