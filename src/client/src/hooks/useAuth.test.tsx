import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createMemoryRouter, RouterProvider, useLocation } from 'react-router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { configureHttpClient } from '@/api/http-client';
import { queryKeys } from '@/api/query-keys';
import { configureAuth } from '@/app/configure-auth';
import { createQueryClient } from '@/app/providers';
import { useCurrentAdmin, useLogin, useLogout } from '@/hooks/useAuth';
import { isApiError } from '@/lib/api-error';
import { LOGIN_REDIRECT } from '@/lib/auth-redirect';
import { AUTH_STORAGE_KEY } from '@/stores/auth-storage';
import { useAuthStore } from '@/stores/auth.store';

// The hooks, the store, the HTTP client and configureAuth together, with `fetch` replaced per test.

const inAnHour = new Date(Date.now() + 60 * 60 * 1000).toISOString();
const credentials = { email: 'admin@example.com', password: 'correct horse' };

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
  });
}

function WhereAmI() {
  const location = useLocation();
  return <p>{`at ${location.pathname}${location.search}`}</p>;
}

function LoginProbe() {
  const login = useLogin();

  return (
    <div>
      <WhereAmI />
      <button type="button" onClick={() => login.mutate({ credentials, rememberMe: true })}>
        login
      </button>
      {login.isSuccess && <p>signed in</p>}
      {login.error && <p>{`failed ${isApiError(login.error) ? login.error.errorCode : '?'}`}</p>}
    </div>
  );
}

function AdminProbe() {
  const admin = useCurrentAdmin();
  const logout = useLogout();

  return (
    <div>
      <WhereAmI />
      {admin.data && <p>{`hello ${admin.data.email}`}</p>}
      <button type="button" onClick={() => logout.mutate()}>
        logout
      </button>
    </div>
  );
}

function renderAt(path: string) {
  const queryClient = createQueryClient();
  const router = createMemoryRouter(
    [
      { path: LOGIN_REDIRECT.path, element: <LoginProbe /> },
      { path: '/admin', element: <AdminProbe /> },
    ],
    { initialEntries: [path] },
  );
  configureAuth(router);

  render(
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );

  return { router, queryClient };
}

describe('auth hooks', () => {
  const fetchMock = vi.fn<(input: RequestInfo | URL, init?: RequestInit) => Promise<Response>>();
  const user = userEvent.setup();

  beforeEach(() => {
    fetchMock.mockReset();
    vi.stubGlobal('fetch', fetchMock);
    localStorage.clear();
    sessionStorage.clear();
    useAuthStore.getState().signOut();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    configureHttpClient({ getAccessToken: () => null, onUnauthorized: () => undefined });
  });

  it('useLogin stores the session with the remember-me choice and sends no stale token', async () => {
    fetchMock.mockResolvedValue(json({ accessToken: 'jwt', expiresAt: inAnHour }));

    renderAt(LOGIN_REDIRECT.path);
    await user.click(screen.getByRole('button', { name: 'login' }));

    expect(await screen.findByText('signed in')).toBeInTheDocument();
    expect(useAuthStore.getState()).toMatchObject({
      accessToken: 'jwt',
      expiresAt: inAnHour,
      rememberMe: true,
    });
    expect(localStorage.getItem(AUTH_STORAGE_KEY)).not.toBeNull();

    const [url, init] = fetchMock.mock.calls[0]!;
    expect(String(url)).toContain('/api/v1/auth/login');
    expect(init?.method).toBe('POST');
    expect(new Headers(init?.headers).has('Authorization')).toBe(false);
  });

  it('useLogin hands a wrong password back as the ApiError without touching the session', async () => {
    fetchMock.mockResolvedValue(
      json({ status: 401, errorCode: 'auth.invalid_credentials', traceId: 't' }, 401),
    );

    const { router } = renderAt(LOGIN_REDIRECT.path);
    await user.click(screen.getByRole('button', { name: 'login' }));

    expect(await screen.findByText('failed auth.invalid_credentials')).toBeInTheDocument();
    expect(useAuthStore.getState().accessToken).toBeNull();
    expect(router.state.location.search).toBe('');
  });

  it('useCurrentAdmin loads the admin with the token; useLogout clears everything even if the server fails', async () => {
    useAuthStore.getState().signIn({ accessToken: 'jwt', expiresAt: inAnHour }, true);
    fetchMock.mockImplementation((input) =>
      String(input).endsWith('/api/v1/auth/me')
        ? Promise.resolve(json({ email: credentials.email, lastLoginAt: null }))
        : Promise.reject(new TypeError('Failed to fetch')),
    );

    const { queryClient } = renderAt('/admin');
    expect(await screen.findByText(`hello ${credentials.email}`)).toBeInTheDocument();
    expect(new Headers(fetchMock.mock.calls[0]![1]?.headers).get('Authorization')).toBe(
      'Bearer jwt',
    );

    await user.click(screen.getByRole('button', { name: 'logout' }));

    expect(await screen.findByText(`at ${LOGIN_REDIRECT.path}`)).toBeInTheDocument();
    expect(useAuthStore.getState().accessToken).toBeNull();
    expect(localStorage.getItem(AUTH_STORAGE_KEY)).toBeNull();
    expect(queryClient.getQueryData(queryKeys.auth.me())).toBeUndefined();
  });

  it('a 401 on an authenticated request ends the session and redirects with the reason', async () => {
    useAuthStore.getState().signIn({ accessToken: 'revoked', expiresAt: inAnHour }, false);
    fetchMock.mockResolvedValue(
      json({ status: 401, errorCode: 'auth.unknown_account', traceId: 't' }, 401),
    );

    const { router } = renderAt('/admin');

    expect(
      await screen.findByText(
        `at ${LOGIN_REDIRECT.path}?${LOGIN_REDIRECT.reasonParam}=${LOGIN_REDIRECT.reasons.sessionExpired}`,
      ),
    ).toBeInTheDocument();
    expect(router.state.location.state).toEqual({ from: '/admin' });
    expect(useAuthStore.getState().accessToken).toBeNull();
    expect(sessionStorage.getItem(AUTH_STORAGE_KEY)).toBeNull();
  });
});
