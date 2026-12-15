import { useEffect, useState } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router';

import { LOGIN_REDIRECT, loginRedirectPath, type LoginRedirectState } from '@/lib/auth-redirect';
import { isSessionActive, useAuthStore } from '@/stores/auth.store';

type Verdict = 'active' | 'expired' | 'anonymous';

/**
 * Layout route around the admin pages: renders them while the session is active and otherwise sends the
 * admin to the login screen, remembering where they wanted to go. A token that is past its expiry adds
 * `?reason=session-expired` so the login screen can explain, and is cleared from the store.
 *
 * The verdict is taken once, when the guard mounts. A session that ends later is ended by useLogout or by
 * the HTTP client's 401 handler, and each of those navigates to the login screen itself; deciding again
 * here would fire a second redirect that races with theirs and loses the reason.
 */
export function RequireAuth() {
  const location = useLocation();
  const signOut = useAuthStore((state) => state.signOut);
  const [verdict] = useState<Verdict>(() => judge(useAuthStore.getState()));

  useEffect(() => {
    if (verdict === 'expired') {
      signOut();
    }
  }, [verdict, signOut]);

  if (verdict === 'active') {
    return <Outlet />;
  }

  const state: LoginRedirectState = { from: location.pathname };
  const reason = verdict === 'expired' ? LOGIN_REDIRECT.reasons.sessionExpired : undefined;

  return <Navigate replace to={loginRedirectPath(reason)} state={state} />;
}

function judge(session: { accessToken: string | null; expiresAt: string | null }): Verdict {
  if (isSessionActive(session)) {
    return 'active';
  }

  return session.accessToken ? 'expired' : 'anonymous';
}
