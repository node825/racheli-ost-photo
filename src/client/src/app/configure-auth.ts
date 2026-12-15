import type { DataRouter } from 'react-router';

import { configureHttpClient } from '@/api/http-client';
import { LOGIN_REDIRECT, loginRedirectPath, type LoginRedirectState } from '@/lib/auth-redirect';
import { useAuthStore } from '@/stores/auth.store';

/**
 * Plugs the auth store into the HTTP client, once, at startup. The router arrives as a parameter instead
 * of an import: the router imports the pages, the pages import the hooks and the hooks import the HTTP
 * client, so importing the router from here would close a circle.
 */
export function configureAuth(router: DataRouter): void {
  configureHttpClient({
    getAccessToken: () => useAuthStore.getState().accessToken,
    onUnauthorized: () => {
      // The server rejected a token it was given: the session is over, whatever the client believed.
      useAuthStore.getState().signOut();

      const current = router.state.location.pathname;
      const state: LoginRedirectState | undefined =
        current === LOGIN_REDIRECT.path ? undefined : { from: current };

      void router.navigate(loginRedirectPath(LOGIN_REDIRECT.reasons.sessionExpired), {
        replace: true,
        state,
      });
    },
  });
}
