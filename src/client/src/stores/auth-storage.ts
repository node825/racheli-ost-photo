/**
 * Where the admin session lives between page loads.
 *
 * Zustand's `persist` middleware binds a store to one storage when the store is created, but remember-me
 * needs the choice per sign-in: localStorage outlives the browser window, sessionStorage ends with the tab.
 * Reading both at startup and writing the one that was chosen is a dozen lines, easier to follow and to
 * test than the middleware's hydration callbacks, so the storage is hand-rolled here. Every access sits in
 * try/catch: storage can be missing or blocked (private mode, quota, embedded frames) and the app must
 * still start.
 */

export const AUTH_STORAGE_KEY = 'rop.auth-session';

export interface StoredSession {
  accessToken: string;
  expiresAt: string;
}

export interface StoredAuth extends StoredSession {
  rememberMe: boolean;
}

/** Restores the session saved by the last sign-in; the storage it was found in tells remember-me. */
export function readStoredAuth(): StoredAuth | null {
  const remembered = read(storageFor(true));
  if (remembered) {
    return { ...remembered, rememberMe: true };
  }

  const forThisTab = read(storageFor(false));
  return forThisTab ? { ...forThisTab, rememberMe: false } : null;
}

/** Saves the session where remember-me says, and makes sure the other storage holds nothing. */
export function writeStoredAuth(session: StoredSession, rememberMe: boolean): void {
  write(storageFor(rememberMe), session);
  remove(storageFor(!rememberMe));
}

export function clearStoredAuth(): void {
  remove(storageFor(true));
  remove(storageFor(false));
}

function storageFor(rememberMe: boolean): Storage | null {
  try {
    return rememberMe ? globalThis.localStorage : globalThis.sessionStorage;
  } catch {
    return null;
  }
}

function read(storage: Storage | null): StoredSession | null {
  try {
    const raw = storage?.getItem(AUTH_STORAGE_KEY);
    if (!raw) {
      return null;
    }

    const parsed: unknown = JSON.parse(raw);
    return isStoredSession(parsed)
      ? { accessToken: parsed.accessToken, expiresAt: parsed.expiresAt }
      : null;
  } catch {
    return null;
  }
}

function write(storage: Storage | null, session: StoredSession): void {
  try {
    storage?.setItem(AUTH_STORAGE_KEY, JSON.stringify(session));
  } catch {
    // Storage is unavailable: the session lives in memory until the page closes.
  }
}

function remove(storage: Storage | null): void {
  try {
    storage?.removeItem(AUTH_STORAGE_KEY);
  } catch {
    // Nothing could have been stored, so there is nothing to clear.
  }
}

function isStoredSession(value: unknown): value is StoredSession {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const candidate = value as Partial<StoredSession>;
  return typeof candidate.accessToken === 'string' && typeof candidate.expiresAt === 'string';
}
