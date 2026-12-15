/**
 * The one place that spells out where an admin without a session is sent, and how the login screen learns
 * why. RequireAuth, the HTTP client's 401 handler, useLogout and the Login screen all read it, so the URL
 * `/admin/login?reason=session-expired` is never typed twice.
 */
export const LOGIN_REDIRECT = {
  /** Admin routes carry no language prefix. */
  path: '/admin/login',
  /** Query parameter the login screen reads to show a message. */
  reasonParam: 'reason',
  reasons: {
    sessionExpired: 'session-expired',
  },
} as const;

export type LoginRedirectReason =
  (typeof LOGIN_REDIRECT.reasons)[keyof typeof LOGIN_REDIRECT.reasons];

/** Router state carried along with the redirect: where the admin wanted to go. */
export interface LoginRedirectState {
  from: string;
}

/** `/admin/login`, or `/admin/login?reason=session-expired` when there is something to tell the admin. */
export function loginRedirectPath(reason?: LoginRedirectReason): string {
  if (!reason) {
    return LOGIN_REDIRECT.path;
  }

  const query = new URLSearchParams({ [LOGIN_REDIRECT.reasonParam]: reason });
  return `${LOGIN_REDIRECT.path}?${query.toString()}`;
}
