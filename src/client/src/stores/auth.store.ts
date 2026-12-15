import { create } from 'zustand';

import {
  clearStoredAuth,
  readStoredAuth,
  type StoredSession,
  writeStoredAuth,
} from '@/stores/auth-storage';

/** What a successful login hands over: the same shape as the server's LoginResponseDto. */
export type AuthSession = StoredSession;

interface AuthSessionState {
  /** The JWT the HTTP client sends as a bearer token; null when nobody is signed in. */
  accessToken: string | null;
  /** When the token stops working, ISO 8601 as the login response gave it. */
  expiresAt: string | null;
  /** Remember-me keeps the session in localStorage so it survives closing the browser. */
  rememberMe: boolean;
}

interface AuthState extends AuthSessionState {
  signIn: (session: AuthSession, rememberMe: boolean) => void;
  signOut: () => void;
}

const signedOut: AuthSessionState = { accessToken: null, expiresAt: null, rememberMe: false };

/**
 * The admin session: token, expiry and the remember-me choice. Only the credentials live here; who the
 * admin is (`/auth/me`) is server data and belongs to TanStack Query (see useCurrentAdmin).
 */
export const useAuthStore = create<AuthState>((set) => ({
  ...restoredState(),
  signIn: (session, rememberMe) => {
    writeStoredAuth(session, rememberMe);
    set({ accessToken: session.accessToken, expiresAt: session.expiresAt, rememberMe });
  },
  signOut: () => {
    clearStoredAuth();
    set(signedOut);
  },
}));

/** True only while a token exists and its expiry is still ahead; an expired token is as good as none. */
export function isSessionActive(
  session: Pick<AuthSessionState, 'accessToken' | 'expiresAt'>,
  now: number = Date.now(),
): boolean {
  if (!session.accessToken || !session.expiresAt) {
    return false;
  }

  const expiresAt = Date.parse(session.expiresAt);
  return Number.isFinite(expiresAt) && expiresAt > now;
}

/** The session the last sign-in left in storage, or the signed-out state. Expired tokens are kept on
 * purpose: RequireAuth uses them to tell "session expired" apart from "never signed in". */
function restoredState(): AuthSessionState {
  const stored = readStoredAuth();
  return stored
    ? {
        accessToken: stored.accessToken,
        expiresAt: stored.expiresAt,
        rememberMe: stored.rememberMe,
      }
    : signedOut;
}
