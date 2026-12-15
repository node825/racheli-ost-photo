import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import i18next from 'i18next';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import '@/i18n';
import { createQueryClient } from '@/app/providers';
import { routes } from '@/app/router';
import { greetingPeriodOf } from '@/features/admin/dashboard/dashboard-time';
import { applyLanguage, DEFAULT_LANGUAGE } from '@/i18n';
import { LOGIN_REDIRECT } from '@/lib/auth-redirect';
import type { HealthReport } from '@/services/health.service';
import { useAuthStore } from '@/stores/auth.store';
import { ADMIN_LANGUAGE_STORAGE_KEY, useUiStore } from '@/stores/ui.store';
import type { DashboardSummaryDto } from '@/types/api';

// The admin tree through the real routes: AdminRoot, RequireAuth, AdminLayout, the stubs, the hooks and
// the HTTP client, with `fetch` replaced by fixture responses. Text is asserted through i18next, never as
// literals.

const t = i18next.t.bind(i18next);
const inAnHour = new Date(Date.now() + 60 * 60 * 1000).toISOString();
const findTimeout = { timeout: 10_000 };

const dashboard: DashboardSummaryDto = {
  newRequests: 3,
  requestsThisMonth: 5,
  unpublishedPhotos: 41,
  publishedPhotos: 120,
  totalPhotos: 161,
  latestRequests: [],
};

const health: HealthReport = {
  status: 'Healthy',
  totalDurationMs: 3.2,
  checks: [
    { name: 'database', status: 'Healthy', description: null, durationMs: 2.1 },
    { name: 'media-folder', status: 'Healthy', description: null, durationMs: 0.4 },
  ],
};

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
  });
}

/** Routes a request to its fixture by path and method, like the real API would answer. */
function answer(url: URL, init?: RequestInit): Response {
  if (url.pathname === '/api/v1/auth/logout' && init?.method === 'POST') {
    return new Response(null, { status: 204 });
  }

  switch (url.pathname) {
    case '/api/v1/admin/dashboard':
      return json(dashboard);
    case '/api/v1/admin/categories':
      return json([]);
    case '/health':
      return json(health);
    default:
      return json({ status: 404, errorCode: 'resource.not_found', traceId: 'test' }, 404);
  }
}

const fetchMock = vi.fn((input: RequestInfo | URL, init?: RequestInit) =>
  Promise.resolve(answer(new URL(String(input)), init)),
);

function renderAt(path: string) {
  const router = createMemoryRouter(routes, { initialEntries: [path] });

  render(
    <QueryClientProvider client={createQueryClient()}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );

  return router;
}

function signIn() {
  useAuthStore.getState().signIn({ accessToken: 'jwt', expiresAt: inAnHour }, false);
}

function requests(pathname: string, method = 'GET'): URL[] {
  return fetchMock.mock.calls
    .filter(([, init]) => (init?.method ?? 'GET') === method)
    .map(([input]) => new URL(String(input)))
    .filter((url) => url.pathname === pathname);
}

const findLoginEmail = () => screen.findByLabelText(t('admin.login.email'), undefined, findTimeout);
const findPageHeading = (name: string) =>
  screen.findByRole('heading', { level: 1, name }, findTimeout);
/** The dashboard's H1 is the time-of-day greeting, read without the dancing-letter markup. */
const dashboardGreeting = (translate = t) =>
  String(translate(`admin.dashboard.greeting.${greetingPeriodOf(new Date())}`)).replace(
    /[[\]]/g,
    '',
  );
/** The rotated letter splits the heading's accessible name, so the dashboard H1 is matched by its text. */
const findDashboardHeading = (translate = t) =>
  waitFor(() => {
    const heading = screen.getByRole('heading', { level: 1 });
    expect(heading).toHaveTextContent(dashboardGreeting(translate));
    return heading;
  }, findTimeout);
const adminNav = () => screen.getByRole('navigation', { name: t('admin.nav.section') });

describe('admin routing', () => {
  const user = userEvent.setup();

  beforeEach(async () => {
    fetchMock.mockClear();
    vi.stubGlobal('fetch', fetchMock);
    localStorage.clear();
    sessionStorage.clear();
    useAuthStore.getState().signOut();
    useUiStore.setState({ adminLanguage: DEFAULT_LANGUAGE });
    await applyLanguage(DEFAULT_LANGUAGE);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    document.title = '';
  });

  it('sends an anonymous visit to an admin page to the login screen without touching the API', async () => {
    const router = renderAt('/admin/photos');

    expect(await findLoginEmail()).toBeInTheDocument();
    expect(router.state.location.pathname).toBe(LOGIN_REDIRECT.path);
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('renders the shell for a signed-in admin: five nav links, the dashboard, the badge and the status', async () => {
    signIn();
    const router = renderAt('/admin');

    expect(await findDashboardHeading()).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/admin');
    // The title is set in an effect after the first paint, so it is awaited like the heading.
    await waitFor(() =>
      expect(document.title).toBe(t('meta.pageTitle', { page: t('admin.dashboard.pageTitle') })),
    );
    expect(document.documentElement.dir).toBe('rtl');
    expect(document.documentElement.lang).toBe('he');

    const links = within(adminNav()).getAllByRole('link');
    expect(links.map((link) => link.getAttribute('href'))).toEqual([
      '/admin',
      '/admin/photos',
      '/admin/catalog',
      '/admin/bookings',
      '/admin/content',
    ]);
    expect(links[0]).toHaveAttribute('aria-current', 'page');
    expect(links[1]).not.toHaveAttribute('aria-current');

    // The badge arrives with the dashboard summary, asked in the admin language.
    expect(await within(links[3]!).findByText('3')).toBeInTheDocument();
    expect(links[3]).toHaveAccessibleName(
      `${t('admin.nav.bookings')} ${t('admin.nav.newRequests', { count: 3 })}`,
    );
    expect(requests('/api/v1/admin/dashboard').map((url) => url.searchParams.get('lang'))).toEqual([
      'he',
    ]);

    // The status line reads both checks from /health. The dashboard shows them too, so look in the sidebar.
    const sidebar = screen.getByRole('complementary');
    expect(await within(sidebar).findAllByText(t('admin.status.ok'))).toHaveLength(2);
    expect(within(sidebar).getByText(t('admin.status.database'))).toBeInTheDocument();
    expect(within(sidebar).getByText(t('admin.status.media'))).toBeInTheDocument();

    // The footer links to the public site in the same language.
    expect(screen.getByRole('link', { name: t('admin.nav.publicSite') })).toHaveAttribute(
      'href',
      '/he',
    );
  });

  it('moves between the admin pages from the nav and marks the active link', async () => {
    signIn();
    const router = renderAt('/admin');
    await findDashboardHeading();

    await user.click(within(adminNav()).getByRole('link', { name: t('admin.nav.photos') }));

    expect(await findPageHeading(t('admin.photos.title'))).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/admin/photos');
    // The title is set in an effect, which commits after the heading appears.
    await waitFor(() =>
      expect(document.title).toBe(t('meta.pageTitle', { page: t('admin.photos.pageTitle') })),
    );
    expect(within(adminNav()).getByRole('link', { name: t('admin.nav.photos') })).toHaveAttribute(
      'aria-current',
      'page',
    );
    expect(
      within(adminNav()).getByRole('link', { name: t('admin.nav.dashboard') }),
    ).not.toHaveAttribute('aria-current');
  });

  it('shows the not-found page inside the shell for an unknown admin path', async () => {
    signIn();
    renderAt('/admin/nothing-here');

    expect(await findPageHeading(t('notFound.title'))).toBeInTheDocument();
    expect(adminNav()).toBeInTheDocument();
  });

  it('switches the admin language from the sidebar, flips the document direction and remembers it', async () => {
    signIn();
    renderAt('/admin');
    await findDashboardHeading();
    // Let the dashboard's suspense queries settle first: remounting the admin tree with a new key while
    // they are still pending sends React and TanStack Query into an endless re-suspend loop in jsdom.
    await screen.findByText(t('admin.dashboard.stats.newRequests'), undefined, findTimeout);

    await user.click(screen.getByRole('button', { name: t('admin.nav.switchLanguageAria') }));

    await waitFor(() => expect(document.documentElement.dir).toBe('ltr'));
    expect(document.documentElement.lang).toBe('en');
    expect(useUiStore.getState().adminLanguage).toBe('en');
    expect(localStorage.getItem(ADMIN_LANGUAGE_STORAGE_KEY)).toBe('en');

    const en = i18next.getFixedT('en');
    expect(await findDashboardHeading(en)).toBeInTheDocument();
    expect(
      within(adminNav()).getByRole('link', { name: en('admin.nav.dashboard') }),
    ).toBeInTheDocument();
    expect(screen.getByRole('link', { name: en('admin.nav.publicSite') })).toHaveAttribute(
      'href',
      '/en',
    );
    await waitFor(() =>
      expect(
        requests('/api/v1/admin/dashboard').map((url) => url.searchParams.get('lang')),
      ).toContain('en'),
    );
  });

  it('sends a signed-in admin who opens the login screen to the dashboard', async () => {
    signIn();
    const router = renderAt(LOGIN_REDIRECT.path);

    expect(await findDashboardHeading()).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/admin');
    expect(screen.queryByLabelText(t('admin.login.email'))).not.toBeInTheDocument();
  });

  it('signs out from the sidebar: clears the session, shows the login screen and the toast', async () => {
    signIn();
    const router = renderAt('/admin/bookings');
    await findPageHeading(t('admin.bookings.title'));

    await user.click(screen.getByRole('button', { name: t('admin.nav.logout') }));

    expect(await findLoginEmail()).toBeInTheDocument();
    expect(router.state.location.pathname).toBe(LOGIN_REDIRECT.path);
    expect(router.state.location.search).toBe('');
    expect(useAuthStore.getState().accessToken).toBeNull();
    expect(requests('/api/v1/auth/logout', 'POST')).toHaveLength(1);
    expect(await screen.findByText(t('admin.auth.loggedOut'))).toBeInTheDocument();
  });
});
