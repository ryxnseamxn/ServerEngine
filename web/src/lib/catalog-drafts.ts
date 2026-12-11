import { Node, Template } from "./framing";

/** Form state for the admin catalog editors: every input is a string until submit. */

export type TemplateDraft = {
  name: string;
  game: string;
  pelicanEggId: string;
  dockerImage: string;
  startup: string;
  env: string;
  memoryMB: string;
  diskMB: string;
  cpuPercent: string;
  isActive: boolean;
  requiresEula: boolean;
};

export type NodeDraft = {
  name: string;
  pool: string;
  pelicanNodeId: string;
  state: string;
  memoryMB: string;
  diskMB: string;
  cpuPercent: string;
};

export const EMPTY_TEMPLATE_DRAFT: TemplateDraft = {
  name: "",
  game: "",
  pelicanEggId: "",
  dockerImage: "",
  startup: "",
  env: "",
  memoryMB: "2048",
  diskMB: "10240",
  cpuPercent: "100",
  isActive: true,
  requiresEula: false,
};

export const EMPTY_NODE_DRAFT: NodeDraft = {
  name: "",
  pool: "bare-metal",
  pelicanNodeId: "",
  state: "available",
  memoryMB: "8192",
  diskMB: "102400",
  cpuPercent: "100",
};

export function templateToDraft(t: Template): TemplateDraft {
  return {
    ...t,
    pelicanEggId: String(t.pelicanEggId),
    startup: t.startup ?? "",
    env: Object.entries(t.env).map(([key, value]) => `${key}=${value}`).join("\n"),
    memoryMB: String(t.memoryMB),
    diskMB: String(t.diskMB),
    cpuPercent: String(t.cpuPercent),
  };
}

export function nodeToDraft(n: Node): NodeDraft {
  return {
    ...n,
    pelicanNodeId: n.pelicanNodeId === null ? "" : String(n.pelicanNodeId),
    memoryMB: String(n.memoryMB),
    diskMB: String(n.diskMB),
    cpuPercent: String(n.cpuPercent),
  };
}

/** Throws with a user-facing message when a field doesn't parse. */
export function templateRequest(d: TemplateDraft) {
  return {
    name: required("Name", d.name),
    game: required("Game", d.game),
    pelicanEggId: wholeNumber("Egg ID", d.pelicanEggId),
    dockerImage: required("Docker image", d.dockerImage),
    startup: d.startup.trim() || null,
    env: parseEnv(d.env),
    memoryMB: wholeNumber("Memory", d.memoryMB),
    diskMB: wholeNumber("Disk", d.diskMB),
    cpuPercent: wholeNumber("CPU", d.cpuPercent),
    isActive: d.isActive,
    requiresEula: d.requiresEula,
  };
}

/** Throws with a user-facing message when a field doesn't parse. */
export function nodeRequest(d: NodeDraft) {
  return {
    name: required("Name", d.name),
    pool: required("Pool", d.pool),
    pelicanNodeId: d.pelicanNodeId.trim() ? wholeNumber("Pelican node ID", d.pelicanNodeId) : null,
    state: required("State", d.state),
    memoryMB: wholeNumber("Memory", d.memoryMB),
    diskMB: wholeNumber("Disk", d.diskMB),
    cpuPercent: wholeNumber("CPU", d.cpuPercent),
  };
}

function required(label: string, value: string): string {
  const trimmed = value.trim();
  if (!trimmed) throw new Error(`${label} is required.`);
  return trimmed;
}

function wholeNumber(label: string, value: string): number {
  const parsed = Number(value);
  if (!value.trim() || !Number.isInteger(parsed) || parsed < 0) {
    throw new Error(`${label} must be a whole number.`);
  }
  return parsed;
}

/** One KEY=value per line; blank lines are ignored. */
function parseEnv(text: string): Record<string, string> {
  const env: Record<string, string> = {};
  for (const line of text.split("\n").map((l) => l.trim()).filter(Boolean)) {
    const separator = line.indexOf("=");
    if (separator < 1) throw new Error(`Environment line "${line}" must look like KEY=value.`);
    env[line.slice(0, separator).trim()] = line.slice(separator + 1).trim();
  }
  return env;
}
