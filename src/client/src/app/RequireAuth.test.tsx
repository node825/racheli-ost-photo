import { render, screen } from '@testing-library/react';
import { createMemoryRouter, RouterProvider, useLocation } from 'react-router';
import { beforeEach, describe, expect, it } from 'vitest';

import { RequireAuth } from '@/app/RequireAuth';
import { LOGIN_REDIRECT, type LoginRedirectState } from '@/lib/auth-redirect';
import { useAuthStore } from '@/stores/auth.store';

const HOUR = 60 * 60 * 1000;
const inAnHour = new Date(Date.now() + HOUR).toISOString();
const anHourAgo = new Date(Date.now() - HOUR).toISOString();

/** Stands in for the Login screen: shows what the redirect handed over. */
function LoginProbe() {
  const location = useLocation();
  const state = location.state as LoginRedirectState | null;

  return (
    <p>
      login {location.search || '(no query)'} from {state?.from ?? '(nowhere)'}
    </p>
  );
}

function renderAt(path: string) {
  const router = createMemoryRouter(
    [
      {
        path: '/admin',
        element: <RequireAuth />,
        children: [
          { index: true, element: <h1>Dashboard</h1> },
          { path: 'photos', element: <h1>Photos</h1> },
        ],
      },
      { path: LOGIN_REDIRECT.path, element: <LoginProbe /> },
    ],
    { initialEntries: [path] },
  );

  render(<RouterProvider router={router} />);
  return router;
}

describe('RequireAuth', () => {
  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    useAuthStore.getState().signOut();
  });

  it('sends an anonymous visitor to the login screen, replacing the entry and keeping the target', async () => {
    const router = renderAt('/admin/photos');

    expect(await screen.findByText('login (no query) from /admin/photos')).toBeInTheDocument();
    expect(router.state.location.pathname).toBe(LOGIN_REDIRECT.path);
    expect(router.state.location.search).toBe('');
    expect(router.state.historyAction).toBe('REPLACE');
  });

  it('adds the session-expired reason for a token past its expiry and clears it', async () => {
    useAuthStore.setState({ accessToken: 'stale', expiresAt: anHourAgo, rememberMe: true });

    const router = renderAt('/admin');

    expect(
      await screen.findByText(/^login \?reason=session-expired from \/admin$/),
    ).toBeInTheDocument();
    expect(router.state.location.search).toBe(
      `?${LOGIN_REDIRECT.reasonParam}=${LOGIN_REDIRECT.reasons.sessionExpired}`,
    );
    expect(useAuthStore.getState().accessToken).toBeNull();
  });

  it('renders the protected page while the session is active', async () => {
    useAuthStore.getState().signIn({ accessToken: 'jwt', expiresAt: inAnHour }, false);

    renderAt('/admin');

    expect(await screen.findByRole('heading', { name: 'Dashboard' })).toBeInTheDocument();
    expect(screen.queryByText(/^login/)).not.toBeInTheDocument();
  });
});
