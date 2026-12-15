import { QueryClientProvider } from '@tanstack/react-query';
import { act, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import i18next from 'i18next';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import '@/i18n';
import { createQueryClient } from '@/app/providers';
import { routes } from '@/app/router';
import { applyLanguage, DEFAULT_LANGUAGE } from '@/i18n';
import type { HealthReport } from '@/services/health.service';
import { useAuthStore } from '@/stores/auth.store';
import { useUiStore } from '@/stores/ui.store';
import { FakeXmlHttpRequest } from '@/test/fake-xhr';
import type { CategoryDto, DashboardSummaryDto, PagedPhotos, PhotoDto } from '@/types/api';

// The Photos screen through the real routes (/admin/photos inside the admin shell), the real hooks and the
// HTTP client, with `fetch` replaced by fixture responses and XMLHttpRequest by the fake for uploads. Text
// is asserted through i18next, never as literals.

const t = i18next.t.bind(i18next);
const inAnHour = new Date(Date.now() + 60 * 60 * 1000).toISOString();
const findTimeout = { timeout: 10_000 };

function category(id: string, slug: string, name: string, isActive = true): CategoryDto {
  return {
    id,
    slug,
    name,
    description: '',
    nameHe: name,
    nameEn: name,
    descriptionHe: '',
    descriptionEn: '',
    coverPhoto: null,
    publishedPhotoCount: 0,
    totalPhotoCount: 0,
    sortOrder: 0,
    isActive,
    isListed: isActive,
  };
}

function photo(
  id: string,
  alt: string,
  categoryId: string,
  overrides: Partial<PhotoDto> = {},
): PhotoDto {
  return {
    id,
    alt,
    altHe: alt,
    altEn: alt,
    width: 2000,
    height: 1333,
    dominantColorHex: '#D9C2C8',
    categoryId,
    sortOrder: 0,
    isPublished: false,
    isFeatured: false,
    takenAt: null,
    urls: {
      thumb: `/media/thumb/${id}.webp`,
      medium: `/media/medium/${id}.webp`,
      large: `/media/large/${id}.webp`,
    },
    ...overrides,
  };
}

const outdoor = category('c-outdoor', 'outdoor', 'Outdoor');
const studio = category('c-studio', 'studio', 'Studio');
const archive = category('c-archive', 'archive', 'Archive', false);

const puddle = photo('p1', 'Girl in a puddle', outdoor.id, { isPublished: true, isFeatured: true });
const kite = photo('p2', 'Boy with a kite', outdoor.id, { sortOrder: 1 });
const cake = photo('p3', 'Birthday cake', studio.id, { isPublished: true });

const dashboard: DashboardSummaryDto = {
  newRequests: 0,
  requestsThisMonth: 0,
  unpublishedPhotos: 1,
  publishedPhotos: 2,
  totalPhotos: 3,
  latestRequests: [],
};

const health: HealthReport = {
  status: 'Healthy',
  totalDurationMs: 1,
  checks: [],
};

// Mutable per test: the empty states and the upload test change what the "server" holds.
let categoriesFixture: CategoryDto[] = [];
let photosFixture: PhotoDto[] = [];

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
  });
}

function pageOf(items: PhotoDto[]): PagedPhotos {
  return { items, page: 1, pageSize: 100, totalCount: items.length, totalPages: 1, hasMore: false };
}

function bodyOf(init?: RequestInit): Record<string, unknown> {
  return JSON.parse(String(init?.body)) as Record<string, unknown>;
}

/** Routes a request to its fixture by path and method, like the real API would answer. */
function answer(url: URL, init?: RequestInit): Response {
  const method = init?.method ?? 'GET';
  const { pathname } = url;

  if (pathname === '/api/v1/admin/categories') {
    return json(categoriesFixture);
  }

  if (pathname === '/api/v1/admin/photos' && method === 'GET') {
    const slug = url.searchParams.get('category');
    const status = url.searchParams.get('status') ?? 'All';
    const categoryId = categoriesFixture.find((item) => item.slug === slug)?.id;
    const items = photosFixture.filter(
      (item) =>
        (!slug || item.categoryId === categoryId) &&
        (status === 'All' || (status === 'Published') === item.isPublished),
    );
    return json(pageOf(items));
  }

  if (pathname === '/api/v1/admin/photos/reorder' && method === 'PUT') {
    // Apply the new order so the refetch agrees with what the screen shows.
    const order = (JSON.parse(String(init?.body)) as { id: string; sortOrder: number }[]).map(
      (item) => item.id,
    );
    photosFixture = [...photosFixture].sort(
      (a, b) =>
        (order.includes(a.id) ? order.indexOf(a.id) : 100) -
        (order.includes(b.id) ? order.indexOf(b.id) : 100),
    );
    return new Response(null, { status: 204 });
  }

  const match = /^\/api\/v1\/admin\/photos\/([^/]+)(\/published)?$/.exec(pathname);
  const target = match ? photosFixture.find((item) => item.id === match[1]) : undefined;

  if (match && target) {
    if (match[2] && method === 'PATCH') {
      return json({ ...target, isPublished: bodyOf(init).isPublished === true });
    }

    if (!match[2] && method === 'PUT') {
      const body = bodyOf(init);
      return json({ ...target, ...body, alt: body.altHe });
    }

    if (!match[2] && method === 'DELETE') {
      photosFixture = photosFixture.filter((item) => item.id !== target.id);
      return new Response(null, { status: 204 });
    }
  }

  switch (pathname) {
    case '/api/v1/admin/dashboard':
      return json(dashboard);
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

function requests(pathname: string, method = 'GET'): [URL, RequestInit | undefined][] {
  return fetchMock.mock.calls
    .filter(([, init]) => (init?.method ?? 'GET') === method)
    .map(([input, init]): [URL, RequestInit | undefined] => [new URL(String(input)), init])
    .filter(([url]) => url.pathname === pathname);
}

function imageFile(name: string): File {
  return new File(['jpeg bytes'], name, { type: 'image/jpeg' });
}

const gridName = () => t('admin.photos.grid.label');
const findGrid = () => screen.findByRole('list', { name: gridName() }, findTimeout);
const grid = () => screen.getByRole('list', { name: gridName() });
const cards = () => within(grid()).getAllByRole('listitem');
const cardAlts = () => cards().map((card) => within(card).getByRole('img').getAttribute('alt'));
const statusSelect = () => screen.getByLabelText(t('admin.photos.filters.status'));
const categorySelect = () => screen.getByLabelText(t('admin.photos.filters.category'));
const fileInput = () => screen.getByLabelText(t('admin.photos.upload.choose'));
const editButton = (alt: string) =>
  screen.getByRole('button', { name: t('admin.photos.grid.edit', { item: alt }) });
const findEditor = () => screen.findByRole('complementary', { name: t('admin.photos.edit.title') });

describe('PhotosPage', { timeout: 15_000 }, () => {
  const user = userEvent.setup();

  beforeEach(async () => {
    fetchMock.mockClear();
    vi.stubGlobal('fetch', fetchMock);
    FakeXmlHttpRequest.reset();
    vi.stubGlobal('XMLHttpRequest', FakeXmlHttpRequest);
    categoriesFixture = [outdoor, studio, archive];
    photosFixture = [puddle, kite, cake];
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

  it('renders the grid for every category: thumbnails, badges, the featured mark and the count line', async () => {
    renderAt('/admin/photos');
    await findGrid();

    expect(document.title).toBe(t('meta.pageTitle', { page: t('admin.photos.pageTitle') }));
    expect(cardAlts()).toEqual(['Girl in a puddle', 'Boy with a kite', 'Birthday cake']);
    expect(within(grid()).getAllByText(t('admin.common.published'))).toHaveLength(2);
    expect(within(grid()).getAllByText(t('admin.common.unpublished'))).toHaveLength(1);
    expect(within(grid()).getAllByText(t('admin.photos.grid.featured'))).toHaveLength(1);

    const thumbnail = within(grid()).getByRole('img', { name: 'Girl in a puddle' });
    expect(thumbnail.getAttribute('src')).toMatch(/\/media\/thumb\/p1\.webp$/);
    expect(thumbnail).toHaveAttribute('width', '2000');
    expect(thumbnail).toHaveAttribute('height', '1333');

    // The first request asks for every category with the status "All" in the admin language.
    const [url] = requests('/api/v1/admin/photos')[0]!;
    expect(url.searchParams.get('category')).toBeNull();
    expect(url.searchParams.get('status')).toBe('All');
    expect(url.searchParams.get('lang')).toBe('he');

    expect(
      screen.getByText(t('admin.photos.countLine', { count: 3 }), { exact: false }),
    ).toBeVisible();
    expect(screen.getByText(t('admin.photos.reorderLocked'), { exact: false })).toBeVisible();

    // Reordering is not offered across categories: sort order is per category.
    expect(
      within(grid()).queryByRole('button', {
        name: t('admin.common.moveUp', { item: 'Boy with a kite' }),
      }),
    ).not.toBeInTheDocument();

    // The inactive category is listed and marked in the filter.
    expect(
      within(categorySelect()).getByRole('option', {
        name: `Archive ${t('admin.photos.filters.inactiveSuffix')}`,
      }),
    ).toBeInTheDocument();
  });

  it('puts the filters in the URL: the status select requests status=Unpublished, the category select adds its slug', async () => {
    const router = renderAt('/admin/photos');
    await findGrid();

    await user.selectOptions(statusSelect(), 'Unpublished');

    await waitFor(() => expect(router.state.location.search).toBe('?status=Unpublished'));
    await waitFor(() =>
      expect(
        requests('/api/v1/admin/photos').map(([url]) => url.searchParams.get('status')),
      ).toContain('Unpublished'),
    );
    await waitFor(() => expect(cardAlts()).toEqual(['Boy with a kite']));

    await user.selectOptions(categorySelect(), 'studio');

    await waitFor(() =>
      expect(router.state.location.search).toBe('?category=studio&status=Unpublished'),
    );
    const last = requests('/api/v1/admin/photos').at(-1)!;
    expect(last[0].searchParams.get('category')).toBe('studio');
    expect(last[0].searchParams.get('status')).toBe('Unpublished');
    expect(await screen.findByText(t('admin.photos.empty.photos'))).toBeInTheDocument();
  });

  it('opens pre-filtered from the dashboard link ?status=Unpublished', async () => {
    renderAt('/admin/photos?status=Unpublished');
    await findGrid();

    expect(statusSelect()).toHaveValue('Unpublished');
    expect(cardAlts()).toEqual(['Boy with a kite']);
    expect(requests('/api/v1/admin/photos')[0]![0].searchParams.get('status')).toBe('Unpublished');
  });

  it('publishes two selected photos with one PATCH each, toasts the count and clears the selection', async () => {
    renderAt('/admin/photos');
    await findGrid();

    await user.click(
      screen.getByRole('checkbox', {
        name: t('admin.photos.grid.select', { item: 'Boy with a kite' }),
      }),
    );
    await user.click(
      screen.getByRole('checkbox', {
        name: t('admin.photos.grid.select', { item: 'Birthday cake' }),
      }),
    );

    const toolbar = screen.getByRole('toolbar');
    expect(toolbar).toHaveTextContent(t('admin.photos.bulk.selected', { count: 2 }));

    await user.click(within(toolbar).getByRole('button', { name: t('admin.photos.bulk.publish') }));

    expect(
      await screen.findByText(t('admin.photos.bulk.published', { count: 2 })),
    ).toBeInTheDocument();
    const patches = requests('/api/v1/admin/photos/p2/published', 'PATCH').concat(
      requests('/api/v1/admin/photos/p3/published', 'PATCH'),
    );
    expect(patches).toHaveLength(2);
    expect(patches.map(([, init]) => bodyOf(init))).toEqual([
      { isPublished: true },
      { isPublished: true },
    ]);
    await waitFor(() => expect(screen.queryByRole('toolbar')).not.toBeInTheDocument());
  });

  it('opens the editor for one photo and saves the edited alt text with a PUT', async () => {
    renderAt('/admin/photos?category=outdoor');
    await findGrid();

    await user.click(editButton('Boy with a kite'));
    const editor = await findEditor();

    expect(within(editor).getByLabelText(t('admin.photos.edit.category'))).toHaveValue(outdoor.id);
    expect(
      within(editor).getByRole('checkbox', { name: t('admin.photos.edit.published') }),
    ).toHaveAttribute('aria-checked', 'false');

    const altEn = within(editor).getByLabelText(t('admin.photos.edit.altEn'));
    expect(altEn).toHaveValue('Boy with a kite');
    expect(altEn).toHaveAttribute('dir', 'ltr');
    await user.clear(altEn);
    await user.type(altEn, 'Boy flying a red kite');
    await user.click(within(editor).getByRole('button', { name: t('admin.common.save') }));

    expect(await screen.findByText(t('admin.photos.edit.saved'))).toBeInTheDocument();
    const puts = requests('/api/v1/admin/photos/p2', 'PUT');
    expect(puts).toHaveLength(1);
    expect(bodyOf(puts[0]![1])).toEqual({
      categoryId: outdoor.id,
      takenAt: null,
      altHe: 'Boy with a kite',
      altEn: 'Boy flying a red kite',
      isFeatured: false,
    });
  });

  it('publishes from the editor checkbox at once through the published endpoint', async () => {
    renderAt('/admin/photos?category=outdoor');
    await findGrid();

    await user.click(editButton('Boy with a kite'));
    const editor = await findEditor();
    await user.click(
      within(editor).getByRole('checkbox', { name: t('admin.photos.edit.published') }),
    );

    expect(await screen.findByText(t('admin.photos.edit.publishedToast'))).toBeInTheDocument();
    const patches = requests('/api/v1/admin/photos/p2/published', 'PATCH');
    expect(patches).toHaveLength(1);
    expect(bodyOf(patches[0]![1])).toEqual({ isPublished: true });
    expect(requests('/api/v1/admin/photos/p2', 'PUT')).toHaveLength(0);
  });

  it('asks before deleting and sends the DELETE only after the confirmation', async () => {
    renderAt('/admin/photos?category=outdoor');
    await findGrid();

    await user.click(editButton('Boy with a kite'));
    const editor = await findEditor();
    await user.click(within(editor).getByRole('button', { name: t('admin.common.delete') }));

    let dialog = await screen.findByRole('dialog', { name: t('admin.photos.edit.deleteTitle') });
    expect(dialog).toHaveTextContent(t('admin.photos.edit.deleteText'));
    await user.click(within(dialog).getByRole('button', { name: t('admin.common.cancel') }));

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(requests('/api/v1/admin/photos/p2', 'DELETE')).toHaveLength(0);

    await user.click(within(editor).getByRole('button', { name: t('admin.common.delete') }));
    dialog = await screen.findByRole('dialog', { name: t('admin.photos.edit.deleteTitle') });
    await user.click(within(dialog).getByRole('button', { name: t('admin.common.delete') }));

    expect(await screen.findByText(t('admin.photos.edit.deleted'))).toBeInTheDocument();
    expect(requests('/api/v1/admin/photos/p2', 'DELETE')).toHaveLength(1);
    await waitFor(() => expect(cardAlts()).toEqual(['Girl in a puddle']));
    expect(
      screen.queryByRole('complementary', { name: t('admin.photos.edit.title') }),
    ).not.toBeInTheDocument();
  });

  it('uploads picked files to the filtered category, shows the progress and toasts the count', async () => {
    renderAt('/admin/photos?category=outdoor');
    await findGrid();

    await user.upload(fileInput(), [imageFile('one.jpg'), imageFile('two.jpg')]);
    await waitFor(() => expect(FakeXmlHttpRequest.instances).toHaveLength(1));

    const xhr = FakeXmlHttpRequest.last;
    expect(xhr.method).toBe('POST');
    expect(new URL(xhr.url).pathname).toBe('/api/v1/admin/photos');
    const sent = xhr.sentBody as FormData;
    expect(sent.get('categoryId')).toBe(outdoor.id);
    expect(sent.getAll('files')).toHaveLength(2);

    act(() => xhr.progress(50, 100));
    const bar = screen.getByRole('progressbar', { name: t('admin.photos.upload.progressLabel') });
    expect(bar).toHaveAttribute('aria-valuenow', '50');
    expect(
      screen.getByText(t('admin.photos.upload.uploading', { percent: 50 })),
    ).toBeInTheDocument();

    const created = [photo('p4', 'Outdoor', outdoor.id), photo('p5', 'Outdoor', outdoor.id)];
    photosFixture = [...photosFixture, ...created];
    act(() => xhr.respond(201, created));

    expect(
      await screen.findByText(t('admin.photos.upload.success', { count: 2 })),
    ).toBeInTheDocument();
    expect(screen.queryByRole('progressbar')).not.toBeInTheDocument();
    // The hook invalidates the grid, which now shows the new photos as unpublished.
    await waitFor(() => expect(cards()).toHaveLength(4));
    expect(within(grid()).getAllByText(t('admin.common.unpublished'))).toHaveLength(3);
  });

  it('refuses a file over 20 MB before anything is sent and names it', async () => {
    renderAt('/admin/photos?category=outdoor');
    await findGrid();

    const huge = imageFile('huge.jpg');
    Object.defineProperty(huge, 'size', { value: 21 * 1024 * 1024 });
    await user.upload(fileInput(), [imageFile('fine.jpg'), huge]);

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(t('admin.photos.upload.rejected'));
    expect(alert).toHaveTextContent(
      t('admin.photos.upload.fileLine', {
        name: 'huge.jpg',
        message: t('admin.photos.errors.photo.file.too_large'),
      }),
    );
    expect(alert).not.toHaveTextContent('fine.jpg');
    expect(FakeXmlHttpRequest.instances).toHaveLength(0);
  });

  it('lists the files the server rejected, by position', async () => {
    renderAt('/admin/photos?category=outdoor');
    await findGrid();

    await user.upload(fileInput(), [imageFile('ok.jpg'), imageFile('broken.jpg')]);
    await waitFor(() => expect(FakeXmlHttpRequest.instances).toHaveLength(1));
    act(() =>
      FakeXmlHttpRequest.last.respond(400, {
        status: 400,
        errorCode: 'validation.failed',
        traceId: 't',
        errors: { 'files[1]': ['photo.invalid_image'] },
      }),
    );

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(
      t('admin.photos.upload.fileLine', {
        name: 'broken.jpg',
        message: t('admin.photos.errors.photo.invalid_image'),
      }),
    );
    expect(alert).not.toHaveTextContent('ok.jpg');
  });

  it('asks for a target category when every category is on screen, then uploads into the picked one', async () => {
    renderAt('/admin/photos');
    await findGrid();

    expect(screen.getByText(t('admin.photos.upload.pickCategoryFirst'))).toBeInTheDocument();
    expect(screen.getByRole('button', { name: t('admin.photos.upload.choose') })).toBeDisabled();

    await user.selectOptions(
      screen.getByLabelText(t('admin.photos.upload.targetCategory')),
      studio.id,
    );

    expect(screen.queryByText(t('admin.photos.upload.pickCategoryFirst'))).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: t('admin.photos.upload.choose') })).toBeEnabled();

    await user.upload(fileInput(), imageFile('studio.jpg'));
    await waitFor(() => expect(FakeXmlHttpRequest.instances).toHaveLength(1));
    expect((FakeXmlHttpRequest.last.sentBody as FormData).get('categoryId')).toBe(studio.id);
  });

  it('reorders inside one category with the move buttons: the new order shows at once and is persisted', async () => {
    renderAt('/admin/photos?category=outdoor');
    await findGrid();
    expect(cardAlts()).toEqual(['Girl in a puddle', 'Boy with a kite']);
    expect(screen.getByText(t('admin.photos.reorderHint'), { exact: false })).toBeVisible();

    await user.click(
      screen.getByRole('button', { name: t('admin.common.moveUp', { item: 'Boy with a kite' }) }),
    );

    expect(cardAlts()).toEqual(['Boy with a kite', 'Girl in a puddle']);
    await waitFor(() => expect(requests('/api/v1/admin/photos/reorder', 'PUT')).toHaveLength(1));
    expect(
      JSON.parse(String(requests('/api/v1/admin/photos/reorder', 'PUT')[0]![1]?.body)),
    ).toEqual([
      { id: 'p2', sortOrder: 0 },
      { id: 'p1', sortOrder: 1 },
    ]);
    // After the refetch the server order is the one on screen.
    await waitFor(() => expect(requests('/api/v1/admin/photos').length).toBeGreaterThan(1));
    expect(cardAlts()).toEqual(['Boy with a kite', 'Girl in a puddle']);
  });

  it('shows the empty state when no photo matches the filter', async () => {
    photosFixture = [];
    renderAt('/admin/photos');

    expect(
      await screen.findByText(t('admin.photos.empty.photos'), undefined, findTimeout),
    ).toBeInTheDocument();
    expect(screen.getByText(t('admin.photos.upload.title'))).toBeInTheDocument();
  });

  it('shows the no-categories state with a link to the catalog instead of the upload zone', async () => {
    categoriesFixture = [];
    renderAt('/admin/photos');

    expect(
      await screen.findByText(t('admin.photos.empty.categories'), undefined, findTimeout),
    ).toBeInTheDocument();
    expect(screen.getByRole('link', { name: t('admin.photos.empty.toCatalog') })).toHaveAttribute(
      'href',
      '/admin/catalog',
    );
    expect(screen.queryByText(t('admin.photos.upload.title'))).not.toBeInTheDocument();
    expect(requests('/api/v1/admin/photos')).toHaveLength(0);
  });
});
