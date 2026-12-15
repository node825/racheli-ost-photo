import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import i18next from 'i18next';
import { createMemoryRouter, RouterProvider, type InitialEntry } from 'react-router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import '@/i18n';
import { createQueryClient } from '@/app/providers';
import { LoginPage } from '@/features/admin/login/LoginPage';
import { LOGIN_REDIRECT, type LoginRedirectState } from '@/lib/auth-redirect';
import { AUTH_STORAGE_KEY } from '@/stores/auth-storage';
import { useAuthStore } from '@/stores/auth.store';

// The Login screen through a memory router, the real hooks, store and HTTP client, with `fetch` replaced
// by fixture responses. Text is asserted through i18next, never as literals.

const t = i18next.t.bind(i18next);
const inAnHour = new Date(Date.now() + 60 * 60 * 1000).toISOString();
const credentials = { email: 'admin@example.com', password: 'correct horse' };
const sessionExpiredEntry = `${LOGIN_REDIRECT.path}?${LOGIN_REDIRECT.reasonParam}=${LOGIN_REDIRECT.reasons.sessionExpired}`;

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
  });
}

const fetchMock = vi.fn<(input: RequestInfo | URL, init?: RequestInit) => Promise<Response>>();

function renderLogin(entry: InitialEntry = LOGIN_REDIRECT.path) {
  const router = createMemoryRouter(
    [
      { path: LOGIN_REDIRECT.path, element: <LoginPage /> },
      { path: '/admin', element: <h1>Dashboard</h1> },
      { path: '/admin/photos', element: <h1>Photos</h1> },
    ],
    { initialEntries: [entry] },
  );

  render(
    <QueryClientProvider client={createQueryClient()}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );

  return router;
}

const emailField = () => screen.getByLabelText(t('admin.login.email'));
const passwordField = () => screen.getByLabelText(t('admin.login.password'));
const submitButton = () => screen.getByRole('button', { name: t('admin.login.submit') });

async function signIn(user: ReturnType<typeof userEvent.setup>, rememberMe = false) {
  await user.type(emailField(), credentials.email);
  await user.type(passwordField(), credentials.password);

  if (rememberMe) {
    await user.click(screen.getByRole('checkbox', { name: t('admin.login.rememberMe') }));
  }

  await user.click(submitButton());
}

function loginPost(): Record<string, unknown> | null {
  const call = fetchMock.mock.calls.find(
    ([input, init]) => String(input).endsWith('/api/v1/auth/login') && init?.method === 'POST',
  );

  return call ? (JSON.parse(String(call[1]?.body)) as Record<string, unknown>) : null;
}

describe('LoginPage', () => {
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
    document.title = '';
  });

  it('renders the card from the reference: eyebrow, dancing title, LTR fields, footer and page title', () => {
    renderLogin();

    expect(screen.getByText(t('admin.login.eyebrow'))).toBeInTheDocument();
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent(
      t('admin.login.title').replace(/[[\]]/g, ''),
    );
    expect(emailField()).toHaveAttribute('dir', 'ltr');
    expect(emailField()).toHaveAttribute('type', 'email');
    expect(emailField()).toHaveAttribute('autocomplete', 'username');
    expect(passwordField()).toHaveAttribute('type', 'password');
    expect(passwordField()).toHaveAttribute('autocomplete', 'current-password');
    expect(screen.getByRole('checkbox', { name: t('admin.login.rememberMe') })).toHaveAttribute(
      'aria-checked',
      'false',
    );
    expect(screen.getByText(t('admin.login.footer'))).toBeInTheDocument();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(document.title).toBe(t('meta.pageTitle', { page: t('admin.login.pageTitle') }));
  });

  it('shows the required messages on an empty submit and never calls the server', async () => {
    renderLogin();

    await user.click(submitButton());

    expect(await screen.findByText(t('errors.auth.email.required'))).toBeInTheDocument();
    expect(screen.getByText(t('errors.auth.password.required'))).toBeInTheDocument();
    expect(emailField()).toHaveAttribute('aria-invalid', 'true');
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('shows the invalid-credentials line under the password on a 401 and keeps the button usable', async () => {
    fetchMock.mockResolvedValue(
      json({ status: 401, errorCode: 'auth.invalid_credentials', traceId: 't' }, 401),
    );

    renderLogin();
    await signIn(user);

    const line = await screen.findByRole('alert');
    expect(line).toHaveTextContent(t('errors.auth.invalid_credentials'));
    expect(passwordField()).toHaveAttribute('aria-invalid', 'true');
    expect(passwordField()).toHaveAttribute('aria-describedby', line.id);
    expect(submitButton()).toBeEnabled();
    expect(useAuthStore.getState().accessToken).toBeNull();
  });

  it('shows the lockout countdown on a 423 and disables the button', async () => {
    fetchMock.mockResolvedValue(
      json(
        {
          status: 423,
          errorCode: 'auth.locked',
          traceId: 't',
          retryAfterSeconds: 90,
          lockedUntil: '2026-10-21T10:01:30.0000000Z',
        },
        423,
      ),
    );

    renderLogin();
    await signIn(user);

    expect(
      await screen.findByText(t('admin.login.lockedFor', { time: '1:30' })),
    ).toBeInTheDocument();
    expect(submitButton()).toBeDisabled();
    expect(passwordField()).not.toHaveAttribute('aria-invalid');
  });

  it('maps server field errors of a 400 onto the fields', async () => {
    fetchMock.mockResolvedValue(
      json(
        {
          status: 400,
          errorCode: 'validation.failed',
          traceId: 't',
          errors: { email: ['auth.email.too_long'] },
        },
        400,
      ),
    );

    renderLogin();
    await signIn(user);

    expect(await screen.findByText(t('errors.auth.email.too_long'))).toBeInTheDocument();
    expect(emailField()).toHaveAttribute('aria-invalid', 'true');
    expect(submitButton()).toBeEnabled();
  });

  it('shows the generic network message when the server cannot be reached', async () => {
    fetchMock.mockRejectedValue(new TypeError('Failed to fetch'));

    renderLogin();
    await signIn(user);

    expect(await screen.findByRole('alert')).toHaveTextContent(t('errors.network.unreachable'));
    expect(submitButton()).toBeEnabled();
  });

  it('stores the session in localStorage with remember-me and lands on /admin', async () => {
    fetchMock.mockResolvedValue(json({ accessToken: 'jwt', expiresAt: inAnHour }));

    const router = renderLogin();
    await signIn(user, true);

    expect(await screen.findByRole('heading', { name: 'Dashboard' })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/admin');
    expect(router.state.historyAction).toBe('REPLACE');
    expect(useAuthStore.getState()).toMatchObject({
      accessToken: 'jwt',
      expiresAt: inAnHour,
      rememberMe: true,
    });
    expect(localStorage.getItem(AUTH_STORAGE_KEY)).not.toBeNull();
    expect(sessionStorage.getItem(AUTH_STORAGE_KEY)).toBeNull();
    expect(loginPost()).toEqual(credentials);
  });

  it('keeps the session for this tab only without remember-me and returns to where the admin wanted to go', async () => {
    fetchMock.mockResolvedValue(json({ accessToken: 'jwt', expiresAt: inAnHour }));
    const state: LoginRedirectState = { from: '/admin/photos' };

    const router = renderLogin({ pathname: LOGIN_REDIRECT.path, state });
    await signIn(user);

    expect(await screen.findByRole('heading', { name: 'Photos' })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/admin/photos');
    expect(useAuthStore.getState().rememberMe).toBe(false);
    expect(sessionStorage.getItem(AUTH_STORAGE_KEY)).not.toBeNull();
    expect(localStorage.getItem(AUTH_STORAGE_KEY)).toBeNull();
  });

  it('explains an expired session when the redirect says so', () => {
    renderLogin(sessionExpiredEntry);

    expect(screen.getByRole('status')).toHaveTextContent(t('admin.auth.sessionExpired'));
    expect(emailField()).toBeInTheDocument();
  });

  it('sends an admin with an active session straight to /admin without rendering the form', async () => {
    useAuthStore.getState().signIn({ accessToken: 'jwt', expiresAt: inAnHour }, false);

    const router = renderLogin();

    expect(await screen.findByRole('heading', { name: 'Dashboard' })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/admin');
    expect(router.state.historyAction).toBe('REPLACE');
    expect(screen.queryByLabelText(t('admin.login.email'))).not.toBeInTheDocument();
    expect(fetchMock).not.toHaveBeenCalled();
  });
});
