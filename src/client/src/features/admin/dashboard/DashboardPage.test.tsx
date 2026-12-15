import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor, within } from '@testing-library/react';
import i18next from 'i18next';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import '@/i18n';
import { createQueryClient } from '@/app/providers';
import { routes } from '@/app/router';
import { applyLanguage, DEFAULT_LANGUAGE } from '@/i18n';
import { todayIsoDate } from '@/lib/format';
import type { HealthReport } from '@/services/health.service';
import { useAuthStore } from '@/stores/auth.store';
import { useUiStore } from '@/stores/ui.store';
import type { BookingRequestDto, CategoryDto, DashboardSummaryDto } from '@/types/api';

import { formatEyebrowDate, greetingPeriodOf } from './dashboard-time';

// The Dashboard through the real routes at /admin: AdminRoot, RequireAuth, AdminLayout, the page, the
// hooks and the HTTP client, with `fetch` replaced by fixture responses. Text is asserted through
// i18next, never as literals.

const t = i18next.t.bind(i18next);
const inAnHour = new Date(Date.now() + 60 * 60 * 1000).toISOString();
const findTimeout = { timeout: 10_000 };

function bookingRequest(overrides: Partial<BookingRequestDto>): BookingRequestDto {
  return {
    id: '00000000-0000-0000-0000-000000000001',
    referenceCode: 'RO-0001',
    fullName: 'Parent One',
    phone: '0501234567',
    whatsAppLink: 'https://wa.me/972501234567',
    email: null,
    packageId: null,
    packageName: 'Classic',
    preferredDate: '2026-11-02',
    childrenCount: null,
    childrenAges: null,
    message: null,
    language: 'He',
    status: 'New',
    allowedTransitions: ['Contacted', 'Cancelled'],
    adminNotes: null,
    createdAt: '2026-10-20T08:00:00Z',
    contactedAt: null,
    scheduledAt: null,
    ...overrides,
  };
}

const latestRequests: BookingRequestDto[] = [
  bookingRequest({ id: 'r1', fullName: 'Parent One', packageName: 'Classic', status: 'New' }),
  bookingRequest({ id: 'r2', fullName: 'Parent Two', packageName: 'Mini', status: 'New' }),
  bookingRequest({ id: 'r3', fullName: 'Parent Three', status: 'Contacted' }),
  bookingRequest({ id: 'r4', fullName: 'Parent Four', status: 'Scheduled' }),
  bookingRequest({
    id: 'r5',
    fullName: 'Parent Five',
    packageName: null,
    preferredDate: null,
    status: 'Completed',
  }),
];

const summary: DashboardSummaryDto = {
  newRequests: 3,
  requestsThisMonth: 5,
  unpublishedPhotos: 41,
  publishedPhotos: 120,
  totalPhotos: 161,
  latestRequests,
};

function category(index: number, isActive: boolean): CategoryDto {
  return {
    id: `c${index}`,
    slug: `category-${index}`,
    name: `Category ${index}`,
    description: '',
    nameHe: `Category ${index}`,
    nameEn: `Category ${index}`,
    descriptionHe: '',
    descriptionEn: '',
    coverPhoto: null,
    publishedPhotoCount: 20,
    totalPhotoCount: 25,
    sortOrder: index,
    isActive,
    isListed: true,
  };
}

/** Six categories, five of them active: the hint counts the active ones. */
const categories: CategoryDto[] = [1, 2, 3, 4, 5].map((index) => category(index, true));
categories.push(category(6, false));

const health: HealthReport = {
  status: 'Degraded',
  totalDurationMs: 3.2,
  checks: [
    { name: 'database', status: 'Healthy', description: null, durationMs: 2.1 },
    { name: 'media-folder', status: 'Unhealthy', description: 'missing', durationMs: 0.4 },
  ],
};

/** Swapped by the empty-state test. */
let dashboardFixture: DashboardSummaryDto = summary;

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
  });
}

function answer(url: URL): Response {
  switch (url.pathname) {
    case '/api/v1/admin/dashboard':
      return json(dashboardFixture);
    case '/api/v1/admin/categories':
      return json(categories);
    case '/health':
      return json(health);
    default:
      return json({ status: 404, errorCode: 'resource.not_found', traceId: 'test' }, 404);
  }
}

const fetchMock = vi.fn((input: RequestInfo | URL) =>
  Promise.resolve(answer(new URL(String(input)))),
);

function renderDashboard() {
  useAuthStore.getState().signIn({ accessToken: 'jwt', expiresAt: inAnHour }, false);
  const router = createMemoryRouter(routes, { initialEntries: ['/admin'] });

  render(
    <QueryClientProvider client={createQueryClient()}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );

  return router;
}

const greeting = () =>
  t(`admin.dashboard.greeting.${greetingPeriodOf(new Date())}`).replace(/[[\]]/g, '');
/** The rotated letter splits the heading's accessible name, so the H1 is matched by its text. */
const findGreeting = () =>
  waitFor(() => {
    const heading = screen.getByRole('heading', { level: 1 });
    expect(heading).toHaveTextContent(greeting());
    return heading;
  }, findTimeout);
const main = () => screen.getByRole('main');
const linkAround = (element: HTMLElement) => element.closest('a');

describe('DashboardPage', () => {
  beforeEach(async () => {
    dashboardFixture = summary;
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

  it('renders the header: today as the eyebrow, the time-of-day greeting and the upload pill', async () => {
    renderDashboard();

    expect(await findGreeting()).toBeInTheDocument();
    // The title is set in an effect, which commits after the heading appears.
    await waitFor(() =>
      expect(document.title).toBe(t('meta.pageTitle', { page: t('admin.dashboard.pageTitle') })),
    );

    const today = screen.getByText(formatEyebrowDate(new Date(), 'he'));
    expect(today.tagName).toBe('TIME');
    expect(today).toHaveAttribute('datetime', todayIsoDate());

    expect(
      within(main()).getByRole('link', { name: t('admin.dashboard.uploadPhotos') }),
    ).toHaveAttribute('href', '/admin/photos');
  });

  it('shows the four numbers and the category count, and links the two work cards to the filtered screens', async () => {
    renderDashboard();
    await findGreeting();

    const page = main();
    expect(await within(page).findByText('3', undefined, findTimeout)).toBeInTheDocument();
    expect(within(page).getByText('41')).toBeInTheDocument();
    expect(within(page).getByText('120')).toBeInTheDocument();
    expect(within(page).getByText('5')).toBeInTheDocument();
    expect(
      await within(page).findByText(
        t('admin.dashboard.stats.publishedPhotosHint', { count: 5 }),
        undefined,
        findTimeout,
      ),
    ).toBeInTheDocument();

    expect(
      linkAround(within(page).getByText(t('admin.dashboard.stats.newRequests'))),
    ).toHaveAttribute('href', '/admin/bookings?status=New');
    expect(
      linkAround(within(page).getByText(t('admin.dashboard.stats.unpublishedPhotos'))),
    ).toHaveAttribute('href', '/admin/photos?status=Unpublished');
    expect(
      linkAround(within(page).getByText(t('admin.dashboard.stats.publishedPhotos'))),
    ).toBeNull();
    expect(
      linkAround(within(page).getByText(t('admin.dashboard.stats.requestsThisMonth'))),
    ).toBeNull();
    expect(
      within(page).getByText(t('admin.dashboard.stats.requestsThisMonthHint')),
    ).toBeInTheDocument();
  });

  it('lists the five latest requests with their status chips and links to all requests', async () => {
    renderDashboard();
    await findGreeting();

    const table = await within(main()).findByRole('table', undefined, findTimeout);
    const [header, ...rows] = within(table).getAllByRole('row');
    expect(rows).toHaveLength(5);
    expect(
      within(header!)
        .getAllByRole('columnheader')
        .map((cell) => cell.textContent),
    ).toEqual([
      t('admin.dashboard.latest.name'),
      t('admin.dashboard.latest.package'),
      t('admin.dashboard.latest.preferredDate'),
      t('admin.dashboard.latest.status'),
    ]);

    const firstRow = within(rows[0]!);
    expect(firstRow.getByText('Parent One')).toBeInTheDocument();
    expect(firstRow.getByText('Classic')).toBeInTheDocument();
    expect(firstRow.getByText('2.11.2026')).toBeInTheDocument();
    expect(firstRow.getByText(t('admin.common.bookingStatus.New'))).toHaveClass('bg-butter');

    expect(within(table).getAllByText(t('admin.common.bookingStatus.New'))).toHaveLength(2);
    expect(within(table).getByText(t('admin.common.bookingStatus.Contacted'))).toHaveClass(
      'bg-sky',
    );
    expect(within(table).getByText(t('admin.common.bookingStatus.Scheduled'))).toHaveClass(
      'bg-lilac',
    );
    expect(within(table).getByText(t('admin.common.bookingStatus.Completed'))).toHaveClass(
      'bg-sage',
    );

    // The fifth request came without a package or a date.
    expect(within(rows[4]!).getAllByText(t('admin.dashboard.latest.notProvided'))).toHaveLength(2);

    expect(
      screen.getByRole('link', { name: t('admin.dashboard.latest.allRequests') }),
    ).toHaveAttribute('href', '/admin/bookings');
  });

  it('offers the three quick actions with the waiting count and the query parameters the other screens read', async () => {
    renderDashboard();
    await findGreeting();

    const card = await within(main()).findByRole(
      'region',
      { name: t('admin.dashboard.quickActions.title') },
      findTimeout,
    );
    const links = within(card).getAllByRole('link');

    expect(links.map((link) => [link.textContent, link.getAttribute('href')])).toEqual([
      [
        t('admin.dashboard.quickActions.approvePhotos', { count: 41 }),
        '/admin/photos?status=Unpublished',
      ],
      [t('admin.dashboard.quickActions.addTestimonial'), '/admin/content?tab=testimonials'],
      [t('admin.dashboard.quickActions.updatePrices'), '/admin/catalog?tab=packages'],
    ]);
  });

  it('reads the database and media folder verdicts from /health', async () => {
    renderDashboard();
    await findGreeting();

    const card = within(main()).getByRole('region', { name: t('admin.status.title') });
    expect(
      await within(card).findByText(t('admin.status.ok'), undefined, findTimeout),
    ).toBeInTheDocument();
    expect(within(card).getByText(t('admin.status.problem'))).toBeInTheDocument();
    expect(within(card).getByText(t('admin.status.database'))).toBeInTheDocument();
    expect(within(card).getByText(t('admin.status.media'))).toBeInTheDocument();
  });

  it('shows the empty state instead of the table when there are no requests yet', async () => {
    dashboardFixture = { ...summary, newRequests: 0, latestRequests: [] };
    renderDashboard();
    await findGreeting();

    expect(
      await within(main()).findByText(t('admin.dashboard.latest.empty'), undefined, findTimeout),
    ).toBeInTheDocument();
    expect(within(main()).queryByRole('table')).not.toBeInTheDocument();
    expect(
      screen.getByRole('link', { name: t('admin.dashboard.latest.allRequests') }),
    ).toBeInTheDocument();
  });

  it('asks the API in the admin language', async () => {
    renderDashboard();
    await findGreeting();
    await within(main()).findByText('41', undefined, findTimeout);

    const asked = fetchMock.mock.calls.map(([input]) => new URL(String(input)));
    expect(
      asked.find((url) => url.pathname === '/api/v1/admin/dashboard')?.searchParams.get('lang'),
    ).toBe('he');
    expect(
      asked.find((url) => url.pathname === '/api/v1/admin/categories')?.searchParams.get('lang'),
    ).toBe('he');
  });
});
