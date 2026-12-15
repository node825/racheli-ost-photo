import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import i18next from 'i18next';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import '@/i18n';
import { createQueryClient } from '@/app/providers';
import { routes } from '@/app/router';
import { applyLanguage, DEFAULT_LANGUAGE } from '@/i18n';
import { useAuthStore } from '@/stores/auth.store';
import { useUiStore } from '@/stores/ui.store';
import type { BookingRequestDto, BookingStatus, PagedBookingRequests } from '@/types/api';

// Screen 12 through the real routes: AdminRoot, RequireAuth, AdminLayout, the page, the hooks and the
// HTTP client, with `fetch` replaced by fixture responses. Text is asserted through i18next, never as
// literals.

const t = i18next.t.bind(i18next);
const inAnHour = new Date(Date.now() + 60 * 60 * 1000).toISOString();
const findTimeout = { timeout: 10_000 };
const BOOKINGS_PATH = '/api/v1/admin/booking-requests';

type BookingSeed = Pick<
  BookingRequestDto,
  'id' | 'referenceCode' | 'fullName' | 'status' | 'allowedTransitions'
> &
  Partial<BookingRequestDto>;

function booking(seed: BookingSeed): BookingRequestDto {
  return {
    phone: '053-0000000',
    whatsAppLink: 'https://wa.me/972530000000',
    email: null,
    packageId: null,
    packageName: null,
    preferredDate: null,
    childrenCount: null,
    childrenAges: null,
    message: null,
    language: 'He',
    adminNotes: null,
    createdAt: '2026-10-20T07:12:00.0000000Z',
    contactedAt: null,
    scheduledAt: null,
    ...seed,
  };
}

const dana = booking({
  id: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa',
  referenceCode: 'RO-1042',
  fullName: 'Dana Levi',
  status: 'New',
  allowedTransitions: ['Contacted', 'Cancelled'],
  phone: '053-1234567',
  whatsAppLink: 'https://wa.me/972531234567',
  email: 'dana@example.com',
  packageId: '33333333-3333-4333-8333-333333333333',
  packageName: 'Classic',
  preferredDate: '2026-11-02',
  childrenCount: 2,
  childrenAges: '3 and 6',
  message: 'Morning hours work best for us.',
});

const noam = booking({
  id: 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb',
  referenceCode: 'RO-1043',
  fullName: 'Noam Cohen',
  status: 'Contacted',
  allowedTransitions: ['Scheduled', 'Cancelled'],
  contactedAt: '2026-10-20T09:00:00.0000000Z',
});

const tal = booking({
  id: 'cccccccc-cccc-4ccc-8ccc-cccccccccccc',
  referenceCode: 'RO-1044',
  fullName: 'Tal Mizrahi',
  status: 'Completed',
  allowedTransitions: [],
  adminNotes: 'Album delivered.',
});

/** The booking status state machine, so a saved status offers the right next moves. */
const transitions: Record<BookingStatus, BookingStatus[]> = {
  New: ['Contacted', 'Cancelled'],
  Contacted: ['Scheduled', 'Cancelled'],
  Scheduled: ['Completed', 'Cancelled'],
  Completed: [],
  Cancelled: [],
};

/** The server's state, reset per test: PATCH and PUT change it, so a reload shows what was saved. */
let rows: BookingRequestDto[] = [];

function resetRows() {
  rows = [dana, noam, tal].map((row) => ({ ...row }));
}

function current(seed: BookingRequestDto): BookingRequestDto {
  return rows.find((row) => row.id === seed.id) ?? seed;
}

function paged(
  items: BookingRequestDto[],
  page: number,
  totalCount: number,
  totalPages: number,
): PagedBookingRequests {
  return { items, page, pageSize: 20, totalCount, totalPages, hasMore: page < totalPages };
}

/** Two pages for "all" (21 requests), one for New, none for Cancelled. */
function listFixture(status: string | null, page: number): PagedBookingRequests {
  if (status === 'New') {
    return paged([current(dana)], 1, 1, 1);
  }

  if (status === 'Cancelled') {
    return paged([], 1, 0, 0);
  }

  return page === 2
    ? paged([current(tal)], 2, 21, 2)
    : paged([current(dana), current(noam)], 1, 21, 2);
}

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
  });
}

function problem(status: number, errorCode: string): Response {
  return json({ status, errorCode, traceId: 'test' }, status);
}

let rejectStatusChange = false;

/** Routes a request to its fixture by path and method, like the real API would answer. */
function answer(url: URL, init?: RequestInit): Response {
  const method = init?.method ?? 'GET';

  if (url.pathname === '/api/v1/admin/dashboard') {
    return json({
      newRequests: 1,
      requestsThisMonth: 3,
      unpublishedPhotos: 0,
      publishedPhotos: 0,
      totalPhotos: 0,
      latestRequests: [],
    });
  }

  if (url.pathname === '/health') {
    return json({ status: 'Healthy', totalDurationMs: 1, checks: [] });
  }

  if (url.pathname === BOOKINGS_PATH) {
    return json(
      listFixture(url.searchParams.get('status'), Number(url.searchParams.get('page') ?? '1')),
    );
  }

  const match = new RegExp(`^${BOOKINGS_PATH}/([^/]+)(?:/(status|notes))?$`).exec(url.pathname);
  const row = match ? rows.find((item) => item.id === match[1]) : undefined;

  if (match && !row) {
    return problem(404, 'booking.not_found');
  }

  if (row && match?.[2] === 'status' && method === 'PATCH') {
    if (rejectStatusChange) {
      return problem(409, 'booking.invalid_transition');
    }

    const { status } = JSON.parse(String(init?.body)) as { status: BookingStatus };
    Object.assign(row, { status, allowedTransitions: transitions[status] });
    return json(row);
  }

  if (row && match?.[2] === 'notes' && method === 'PUT') {
    const { adminNotes } = JSON.parse(String(init?.body)) as { adminNotes: string | null };
    row.adminNotes = adminNotes;
    return json(row);
  }

  if (row && match?.[2] === undefined && method === 'GET') {
    return json(row);
  }

  return problem(404, 'resource.not_found');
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

/** The calls made to one path with one method, as the URL and the init they were sent with. */
function calls(
  pathname: string,
  method = 'GET',
): Array<{ url: URL; init: RequestInit | undefined }> {
  return fetchMock.mock.calls
    .map(([input, init]) => ({ url: new URL(String(input)), init }))
    .filter((call) => call.url.pathname === pathname && (call.init?.method ?? 'GET') === method);
}

const listCalls = () => calls(BOOKINGS_PATH).map((call) => call.url);
const detailCalls = () => calls(`${BOOKINGS_PATH}/${dana.id}`);
const statusLabel = (status: BookingStatus) => t(`admin.common.bookingStatus.${status}`);

const findStatusSelect = () =>
  screen.findByLabelText(t('admin.bookings.statusChange.label'), undefined, findTimeout);
const findPanel = (name: string) => screen.findByRole('article', { name }, findTimeout);

/** The status chip in the panel header; the select below repeats the same label as an option. */
function headerChip(panel: HTMLElement, status: BookingStatus): HTMLElement {
  return within(panel.querySelector('header')!).getByText(statusLabel(status));
}

describe('BookingsPage', () => {
  const user = userEvent.setup();

  beforeEach(async () => {
    fetchMock.mockClear();
    vi.stubGlobal('fetch', fetchMock);
    rejectStatusChange = false;
    resetRows();
    localStorage.clear();
    sessionStorage.clear();
    useAuthStore.getState().signOut();
    useUiStore.setState({ adminLanguage: DEFAULT_LANGUAGE });
    await applyLanguage(DEFAULT_LANGUAGE);
    signIn();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    document.title = '';
  });

  it('lists the first page with status chips, the count on the active chip and the page indicator', async () => {
    renderAt('/admin/bookings');

    expect(
      await screen.findByRole(
        'heading',
        { level: 1, name: t('admin.bookings.title') },
        findTimeout,
      ),
    ).toBeInTheDocument();
    expect(await screen.findByText('RO-1042', undefined, findTimeout)).toBeInTheDocument();
    expect(screen.getByText('RO-1043')).toBeInTheDocument();
    expect(document.title).toBe(t('meta.pageTitle', { page: t('admin.bookings.pageTitle') }));

    const table = screen.getByRole('table', { name: t('admin.bookings.table.caption') });
    expect(within(table).getByText(statusLabel('New'))).toBeInTheDocument();
    expect(within(table).getByText(statusLabel('Contacted'))).toBeInTheDocument();
    expect(within(table).getByText('Classic')).toBeInTheDocument();

    expect(listCalls()).toHaveLength(1);
    expect(Object.fromEntries(listCalls()[0]!.searchParams)).toEqual({
      page: '1',
      pageSize: '20',
      lang: 'he',
    });

    const filters = screen.getByRole('navigation', { name: t('admin.bookings.filters.label') });
    expect(
      within(filters).getByRole('link', {
        name: t('admin.bookings.filters.withCount', {
          label: t('admin.bookings.filters.all'),
          total: 21,
        }),
      }),
    ).toHaveAttribute('aria-current', 'page');
    expect(within(filters).getByRole('link', { name: statusLabel('New') })).not.toHaveAttribute(
      'aria-current',
    );
    expect(
      screen.getByText(t('admin.bookings.pagination.page', { page: 1, total: 2 })),
    ).toBeInTheDocument();
    expect(screen.getByText(t('admin.bookings.detail.placeholder'))).toBeInTheDocument();
  });

  it('filters from the New chip: ?status=New in the URL, status=New in the request, page reset, count shown', async () => {
    const router = renderAt('/admin/bookings?page=2');
    expect(await screen.findByText('RO-1044', undefined, findTimeout)).toBeInTheDocument();

    const filters = screen.getByRole('navigation', { name: t('admin.bookings.filters.label') });
    await user.click(within(filters).getByRole('link', { name: statusLabel('New') }));

    await waitFor(() => expect(router.state.location.search).toBe('?status=New'));
    await waitFor(() =>
      expect(
        listCalls().map((url) => [url.searchParams.get('status'), url.searchParams.get('page')]),
      ).toEqual([
        [null, '2'],
        ['New', '1'],
      ]),
    );
    expect(
      await within(filters).findByRole(
        'link',
        { name: t('admin.bookings.filters.withCount', { label: statusLabel('New'), total: 1 }) },
        findTimeout,
      ),
    ).toHaveAttribute('aria-current', 'page');
    expect(screen.getByText('RO-1042')).toBeInTheDocument();
    expect(screen.queryByText('RO-1044')).not.toBeInTheDocument();
  });

  it('pages with the next button: ?page=2 in the URL and page=2 in the request', async () => {
    const router = renderAt('/admin/bookings');
    expect(await screen.findByText('RO-1042', undefined, findTimeout)).toBeInTheDocument();
    expect(
      screen.getByRole('button', { name: t('admin.bookings.pagination.previous') }),
    ).toBeDisabled();

    await user.click(screen.getByRole('button', { name: t('admin.bookings.pagination.next') }));

    await waitFor(() => expect(router.state.location.search).toBe('?page=2'));
    expect(await screen.findByText('RO-1044', undefined, findTimeout)).toBeInTheDocument();
    expect(listCalls().map((url) => url.searchParams.get('page'))).toEqual(['1', '2']);
    expect(
      screen.getByText(t('admin.bookings.pagination.page', { page: 2, total: 2 })),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('button', { name: t('admin.bookings.pagination.next') }),
    ).toBeDisabled();
    expect(
      screen.getByRole('button', { name: t('admin.bookings.pagination.previous') }),
    ).toBeEnabled();
  });

  it('opens the detail panel for a clicked row, puts its id in the URL and renders the contact links', async () => {
    const router = renderAt('/admin/bookings');

    await user.click(await screen.findByRole('link', { name: dana.fullName }, findTimeout));

    const panel = await findPanel(dana.fullName);
    expect(router.state.location.search).toBe(`?id=${dana.id}`);
    expect(within(panel).getByRole('link', { name: t('common.whatsappAria') })).toHaveAttribute(
      'href',
      dana.whatsAppLink,
    );
    expect(within(panel).getByRole('link', { name: dana.phone })).toHaveAttribute(
      'href',
      `tel:${dana.phone}`,
    );
    expect(within(panel).getByRole('link', { name: dana.email! })).toHaveAttribute(
      'href',
      `mailto:${dana.email}`,
    );
    expect(within(panel).getByText(dana.message!)).toBeInTheDocument();
    expect(within(panel).getByText('Classic')).toBeInTheDocument();
    expect(within(panel).getByText(t('admin.bookings.language.He'))).toBeInTheDocument();
    expect(
      within(panel).getByText(
        t('admin.bookings.detail.childrenBoth', { number: 2, ages: dana.childrenAges }),
      ),
    ).toBeInTheDocument();
    expect(headerChip(panel, 'New')).toBeInTheDocument();
    expect(detailCalls()).toHaveLength(1);
    expect(screen.getByRole('link', { name: dana.fullName })).toHaveAttribute(
      'aria-current',
      'true',
    );
  });

  it('opens the panel straight from ?id= and closes it back to the list', async () => {
    const router = renderAt(`/admin/bookings?id=${noam.id}`);

    const panel = await findPanel(noam.fullName);
    expect(headerChip(panel, 'Contacted')).toBeInTheDocument();
    expect(within(panel).getByText(t('admin.bookings.detail.contactedAt'))).toBeInTheDocument();
    expect(within(panel).getByText(t('admin.bookings.detail.noMessage'))).toBeInTheDocument();

    await user.click(within(panel).getByRole('button', { name: t('common.close') }));

    expect(router.state.location.search).toBe('');
    expect(await screen.findByText(t('admin.bookings.detail.placeholder'))).toBeInTheDocument();
  });

  it('offers only the current status and its allowed transitions in the status select', async () => {
    renderAt(`/admin/bookings?id=${dana.id}`);

    const select = await findStatusSelect();

    expect(select).toHaveValue('New');
    expect(
      within(select)
        .getAllByRole('option')
        .map((option) => (option as HTMLOptionElement).value),
    ).toEqual(['New', 'Contacted', 'Cancelled']);
  });

  it('disables the select and explains when the request has no transitions left', async () => {
    renderAt(`/admin/bookings?id=${tal.id}`);

    const select = await findStatusSelect();

    expect(select).toBeDisabled();
    expect(screen.getByText(t('admin.bookings.statusChange.final'))).toBeInTheDocument();
    expect(screen.getByLabelText(t('admin.bookings.notes.label'))).toHaveValue(tal.adminNotes);
  });

  it('changes the status with a PATCH, confirms with a toast and reloads the request', async () => {
    renderAt(`/admin/bookings?id=${dana.id}`);
    const select = await findStatusSelect();

    await user.selectOptions(select, 'Contacted');

    await waitFor(() =>
      expect(calls(`${BOOKINGS_PATH}/${dana.id}/status`, 'PATCH')).toHaveLength(1),
    );
    const patch = calls(`${BOOKINGS_PATH}/${dana.id}/status`, 'PATCH')[0]!;
    expect(JSON.parse(String(patch.init?.body))).toEqual({ status: 'Contacted' });
    expect(patch.url.searchParams.get('lang')).toBe('he');
    expect(
      await screen.findByText(
        t('admin.bookings.statusChange.success', { status: statusLabel('Contacted') }),
        undefined,
        findTimeout,
      ),
    ).toBeInTheDocument();
    await waitFor(() => expect(detailCalls()).toHaveLength(2));
    await waitFor(() => expect(listCalls()).toHaveLength(2));
    await waitFor(() => expect(select).toHaveValue('Contacted'));
    expect(headerChip(await findPanel(dana.fullName), 'Contacted')).toBeInTheDocument();
    expect(
      within(select)
        .getAllByRole('option')
        .map((option) => (option as HTMLOptionElement).value),
    ).toEqual(['Contacted', 'Scheduled', 'Cancelled']);
  });

  it('shows the translated error and reloads the request when the server answers 409 booking.invalid_transition', async () => {
    rejectStatusChange = true;
    renderAt(`/admin/bookings?id=${dana.id}`);
    const select = await findStatusSelect();

    await user.selectOptions(select, 'Contacted');

    const alert = await screen.findByRole('alert', undefined, findTimeout);
    expect(alert).toHaveTextContent(t('admin.bookings.errors.invalidTransition'));
    expect(select).toHaveAttribute('aria-describedby', alert.id);
    await waitFor(() => expect(detailCalls()).toHaveLength(2));
    expect(select).toHaveValue('New');
    expect(select).toBeEnabled();
  });

  it('saves the internal notes with a PUT and says so', async () => {
    renderAt(`/admin/bookings?id=${dana.id}`);
    const panel = await findPanel(dana.fullName);
    const notes = within(panel).getByLabelText(t('admin.bookings.notes.label'));
    const save = within(panel).getByRole('button', { name: t('admin.common.save') });

    expect(notes).toHaveAttribute('maxlength', '4000');
    expect(notes).toHaveValue('');
    expect(save).toBeDisabled();

    await user.type(notes, 'Prefers mornings');
    expect(save).toBeEnabled();
    await user.click(save);

    await waitFor(() => expect(calls(`${BOOKINGS_PATH}/${dana.id}/notes`, 'PUT')).toHaveLength(1));
    const put = calls(`${BOOKINGS_PATH}/${dana.id}/notes`, 'PUT')[0]!;
    expect(JSON.parse(String(put.init?.body))).toEqual({ adminNotes: 'Prefers mornings' });
    expect(await within(panel).findByRole('status')).toHaveTextContent(
      t('admin.bookings.notes.saved'),
    );
    expect(within(panel).getByRole('button', { name: t('admin.common.save') })).toBeDisabled();
  });

  it('shows the empty state when no request matches the filter', async () => {
    renderAt('/admin/bookings?status=Cancelled');

    expect(
      await screen.findByText(t('admin.bookings.emptyFiltered'), undefined, findTimeout),
    ).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });
});
