import type {
  ActionResult,
  AdvanceTurnResult,
  AuditLogEntry,
  AuthResponse,
  HealthStatus,
  NameCheck,
  PlayerState,
  Property,
  SavedInvestor,
  WorkDealResult,
  WorkTier,
} from './types';

const TOKEN_KEY = 'metrohunt_token';

/** The signed-in player's JWT, kept in localStorage so a refresh keeps the session. */
export const tokenStore = {
  get: (): string | null => localStorage.getItem(TOKEN_KEY),
  set: (token: string): void => localStorage.setItem(TOKEN_KEY, token),
  clear: (): void => localStorage.removeItem(TOKEN_KEY),
};

/** A failed API call. `status` is 0 when the server could not be reached at all. */
export class ApiError extends Error {
  readonly status: number;

  constructor(status: number, message: string) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

const UNREACHABLE = 'Cannot reach the Metro Hunt API on port 5000. Start the server (start.bat) and try again.';

function parseJson(text: string): unknown {
  try {
    return JSON.parse(text);
  } catch {
    return null;
  }
}

function messageFrom(body: unknown): string | null {
  if (body && typeof body === 'object') {
    const { message, title } = body as { message?: unknown; title?: unknown };
    if (typeof message === 'string' && message) return message;
    if (typeof title === 'string' && title) return title;
  }
  return null;
}

async function request<T>(path: string, method: 'GET' | 'POST' = 'GET', body?: unknown): Promise<T> {
  const headers: Record<string, string> = {};
  const token = tokenStore.get();
  if (token) headers.Authorization = `Bearer ${token}`;
  if (body !== undefined) headers['Content-Type'] = 'application/json';

  let response: Response;
  try {
    response = await fetch(path, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
  } catch {
    throw new ApiError(0, UNREACHABLE);
  }

  const text = await response.text();
  const data = text ? parseJson(text) : null;

  if (!response.ok) {
    if (response.status === 401) {
      throw new ApiError(401, 'Your session has expired. Please sign in again.');
    }
    // The API always answers with JSON; a plain-text 5xx comes from the dev proxy when the API is down.
    if (response.status >= 500 && data === null) {
      throw new ApiError(0, UNREACHABLE);
    }
    throw new ApiError(response.status, messageFrom(data) ?? `Request failed (${response.status}).`);
  }

  return data as T;
}

export const api = {
  health: () => request<HealthStatus>('/api/health'),

  checkName: (name: string) => request<NameCheck>(`/api/auth/check-name?name=${encodeURIComponent(name)}`),
  savedInvestors: () => request<SavedInvestor[]>('/api/auth/saved-investors'),
  register: (userName: string, password: string) =>
    request<AuthResponse>('/api/auth/register-investor', 'POST', { userName, password }),
  login: (userName: string, password: string) =>
    request<AuthResponse>('/api/auth/login-investor', 'POST', { userName, password }),

  state: () => request<PlayerState>('/api/game/state'),
  advanceTurn: () => request<AdvanceTurnResult>('/api/game/advance-turn', 'POST'),
  work: (tier: WorkTier) => request<WorkDealResult>(`/api/game/work?tier=${tier}`, 'POST'),
  setTarget: (target: number) => request<PlayerState>(`/api/game/target?target=${target}`, 'POST'),
  abandon: () => request<{ message: string }>('/api/game/abandon', 'POST'),

  listings: () => request<Property[]>('/api/market/properties'),
  buy: (propertyId: number, rowVersion: string) =>
    request<ActionResult>(`/api/market/buy/${propertyId}`, 'POST', { rowVersionBase64: rowVersion }),
  renovate: (propertyId: number) => request<ActionResult>(`/api/market/renovate/${propertyId}`, 'POST'),
  generateListings: (count: number) => request<{ created: number }>(`/api/market/generate?count=${count}`, 'POST'),
  takeLoan: (principal: number) => request<ActionResult>('/api/market/loan', 'POST', { principal }),
  ledger: () => request<AuditLogEntry[]>('/api/market/audit-logs'),
};
