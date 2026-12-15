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
import type { HealthReport } from '@/services/health.service';
import { useAuthStore } from '@/stores/auth.store';
import { useUiStore } from '@/stores/ui.store';
import type {
  CategoryDto,
  CreateCategoryRequest,
  CreatePackageRequest,
  DashboardSummaryDto,
  PackageDto,
  PackageFeatureDto,
  PagedPhotos,
  PhotoDto,
  SetCategoryActiveRequest,
  UpdatePackageRequest,
} from '@/types/api';

import { formatPackagePrice } from './PackagesTab';

// The Catalog screen through the real routes: AdminRoot, RequireAuth, AdminLayout, the page, the hooks and
// the HTTP client, with `fetch` replaced by fixture responses. Text is asserted through i18next, never as
// literals. Reordering is driven through the move buttons: jsdom has no real drag and drop.

const t = i18next.t.bind(i18next);
const inAnHour = new Date(Date.now() + 60 * 60 * 1000).toISOString();
const findTimeout = { timeout: 10_000 };
const testTimeout = 20_000;

const ids = {
  chalaka: '11111111-1111-4111-8111-111111111111',
  outdoor: '22222222-2222-4222-8222-222222222222',
  behind: '33333333-3333-4333-8333-333333333333',
  mini: '44444444-4444-4444-8444-444444444444',
  classic: '55555555-5555-4555-8555-555555555555',
  photo1: '66666666-6666-4666-8666-666666666666',
  photo2: '77777777-7777-4777-8777-777777777777',
};

type CategorySeed = Pick<CategoryDto, 'id' | 'slug' | 'nameHe' | 'nameEn'> & Partial<CategoryDto>;

/** A category as the admin list returns it in Hebrew: `name` is the Hebrew name. */
function category(seed: CategorySeed): CategoryDto {
  return {
    name: seed.nameHe,
    description: seed.descriptionHe ?? '',
    descriptionHe: '',
    descriptionEn: '',
    coverPhoto: null,
    publishedPhotoCount: 0,
    totalPhotoCount: 0,
    sortOrder: 0,
    isActive: true,
    isListed: true,
    ...seed,
  };
}

const categories: CategoryDto[] = [
  category({
    id: ids.chalaka,
    slug: 'chalaka',
    nameHe: 'Chalaka HE',
    nameEn: 'Chalaka',
    descriptionHe: 'First haircut HE',
    publishedPhotoCount: 38,
    totalPhotoCount: 40,
    sortOrder: 0,
  }),
  category({
    id: ids.outdoor,
    slug: 'outdoor',
    nameHe: 'Outdoor HE',
    nameEn: 'Outdoor',
    publishedPhotoCount: 42,
    totalPhotoCount: 45,
    sortOrder: 1,
  }),
  category({
    id: ids.behind,
    slug: 'behind-the-scenes',
    nameHe: 'Behind HE',
    nameEn: 'Behind the scenes',
    isListed: false,
    isActive: false,
    sortOrder: 2,
  }),
];

function feature(id: string, textHe: string, textEn: string, sortOrder: number): PackageFeatureDto {
  return { id, text: textHe, textHe, textEn, sortOrder };
}

type PackageSeed = Pick<PackageDto, 'id' | 'slug' | 'nameHe' | 'nameEn'> & Partial<PackageDto>;

function pkg(seed: PackageSeed): PackageDto {
  return {
    name: seed.nameHe,
    description: '',
    descriptionHe: '',
    descriptionEn: '',
    priceIls: 750,
    durationMinutes: 30,
    includedPhotos: 10,
    sortOrder: 0,
    isActive: true,
    isHighlighted: false,
    isSample: false,
    features: [],
    ...seed,
  };
}

const packages: PackageDto[] = [
  pkg({
    id: ids.mini,
    slug: 'mini',
    nameHe: 'Mini HE',
    nameEn: 'Mini',
    features: [feature('f1', 'Online gallery HE', 'Online gallery', 0)],
  }),
  pkg({
    id: ids.classic,
    slug: 'classic',
    nameHe: 'Classic HE',
    nameEn: 'Classic',
    priceIls: 1200,
    durationMinutes: 90,
    includedPhotos: 30,
    isHighlighted: true,
    sortOrder: 1,
  }),
];

function photo(id: string, alt: string): PhotoDto {
  return {
    id,
    alt,
    altHe: alt,
    altEn: alt,
    width: 2000,
    height: 1333,
    dominantColorHex: '#D9C2C8',
    categoryId: ids.chalaka,
    sortOrder: 0,
    isPublished: true,
    isFeatured: false,
    takenAt: null,
    urls: {
      thumb: `/media/thumb/${id}.webp`,
      medium: `/media/medium/${id}.webp`,
      large: `/media/large/${id}.webp`,
    },
  };
}

function photoPage(items: PhotoDto[]): PagedPhotos {
  return {
    items,
    page: 1,
    pageSize: 100,
    totalCount: items.length,
    totalPages: 1,
    hasMore: false,
  };
}

const chalakaPhotos = photoPage([photo(ids.photo1, 'Smiling toddler'), photo(ids.photo2, 'Cake')]);

const dashboard: DashboardSummaryDto = {
  newRequests: 0,
  requestsThisMonth: 0,
  unpublishedPhotos: 0,
  publishedPhotos: 0,
  totalPhotos: 0,
  latestRequests: [],
};

const health: HealthReport = {
  status: 'Healthy',
  totalDurationMs: 1,
  checks: [
    { name: 'database', status: 'Healthy', description: null, durationMs: 1 },
    { name: 'media-folder', status: 'Healthy', description: null, durationMs: 1 },
  ],
};

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
  });
}

function parseBody<T>(init?: RequestInit): T {
  return JSON.parse(String(init?.body)) as T;
}

function featuresOf(body: CreatePackageRequest | UpdatePackageRequest): PackageFeatureDto[] {
  return body.features.map((line, index) =>
    feature(`new-${index}`, line.textHe, line.textEn, index),
  );
}

/** Routes a request to its fixture by path and method, like the real API would answer. */
function answer(url: URL, init?: RequestInit): Response {
  const method = init?.method ?? 'GET';
  const path = url.pathname;

  if (path === '/api/v1/admin/dashboard') {
    return json(dashboard);
  }

  if (path === '/health') {
    return json(health);
  }

  if (path === '/api/v1/admin/categories') {
    if (method === 'POST') {
      return json(category({ id: 'new-category', ...parseBody<CreateCategoryRequest>(init) }), 201);
    }

    return json(categories);
  }

  if (path === '/api/v1/admin/categories/reorder' && method === 'PUT') {
    return new Response(null, { status: 204 });
  }

  const activeMatch = /^\/api\/v1\/admin\/categories\/([^/]+)\/active$/.exec(path);
  if (activeMatch && method === 'PATCH') {
    const target = categories.find((entry) => entry.id === activeMatch[1]);
    return json({ ...target, ...parseBody<SetCategoryActiveRequest>(init) });
  }

  if (/^\/api\/v1\/admin\/categories\/[^/]+$/.test(path) && method === 'DELETE') {
    return json({ status: 409, errorCode: 'category.has_photos', traceId: 'test' }, 409);
  }

  if (path === '/api/v1/admin/packages') {
    if (method === 'POST') {
      const body = parseBody<CreatePackageRequest>(init);
      return json(pkg({ id: 'new-package', ...body, features: featuresOf(body) }), 201);
    }

    return json(packages);
  }

  const packageMatch = /^\/api\/v1\/admin\/packages\/([^/]+)$/.exec(path);
  if (packageMatch && method === 'PUT') {
    const target = packages.find((entry) => entry.id === packageMatch[1]);
    const body = parseBody<UpdatePackageRequest>(init);
    return json({ ...target, ...body, features: featuresOf(body) });
  }

  if (path === '/api/v1/admin/photos') {
    return json(url.searchParams.get('category') === 'chalaka' ? chalakaPhotos : photoPage([]));
  }

  return json({ status: 404, errorCode: 'resource.not_found', traceId: 'test' }, 404);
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

interface RecordedCall {
  url: URL;
  body: unknown;
}

/** The requests of one method whose path matches, with their JSON bodies parsed. */
function calls(path: string | RegExp, method: string): RecordedCall[] {
  return fetchMock.mock.calls
    .filter(([, init]) => (init?.method ?? 'GET') === method)
    .map(([input, init]) => ({
      url: new URL(String(input)),
      body: init?.body ? (JSON.parse(String(init.body)) as unknown) : null,
    }))
    .filter(({ url }) =>
      typeof path === 'string' ? url.pathname === path : path.test(url.pathname),
    );
}

const findPageHeading = (name: string) =>
  screen.findByRole('heading', { level: 1, name }, findTimeout);
const findCategoryRow = async (name: string) =>
  (await screen.findByText(name, undefined, findTimeout)).closest('tr')!;
const categoryRow = (name: string) => screen.getByText(name).closest('tr')!;
const findPackageCard = async (name: string) =>
  (await screen.findByRole('heading', { level: 3, name }, findTimeout)).closest('li')!;
const packageCard = (name: string) =>
  screen.getByRole('heading', { level: 3, name }).closest('li')!;
const tab = (key: 'categories' | 'packages') =>
  screen.getByRole('tab', { name: t(`admin.catalog.tabs.${key}`) });

describe('CatalogPage', () => {
  const user = userEvent.setup();

  beforeEach(async () => {
    fetchMock.mockClear();
    vi.stubGlobal('fetch', fetchMock);
    localStorage.clear();
    sessionStorage.clear();
    useUiStore.setState({ adminLanguage: DEFAULT_LANGUAGE });
    await applyLanguage(DEFAULT_LANGUAGE);
    useAuthStore.getState().signIn({ accessToken: 'jwt', expiresAt: inAnHour }, false);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    useAuthStore.getState().signOut();
    document.title = '';
  });

  it(
    'renders the categories table from the fixtures and opens the packages tab into the URL',
    async () => {
      const router = renderAt('/admin/catalog');

      expect(await findPageHeading(t('admin.catalog.title'))).toBeInTheDocument();
      expect(document.title).toBe(t('meta.pageTitle', { page: t('admin.catalog.pageTitle') }));
      expect(tab('categories')).toHaveAttribute('aria-selected', 'true');

      const chalaka = await findCategoryRow('Chalaka HE');
      expect(within(chalaka).getByText('Chalaka')).toBeInTheDocument();
      expect(within(chalaka).getByText('chalaka')).toBeInTheDocument();
      expect(
        within(chalaka).getByText(
          t('admin.catalog.categories.photoCounts', { published: 38, total: 40 }),
        ),
      ).toBeInTheDocument();
      expect(within(chalaka).getByText(t('admin.catalog.categories.listed'))).toBeInTheDocument();
      expect(
        within(chalaka).getByRole('switch', {
          name: t('admin.catalog.categories.toggleActive', { name: 'Chalaka HE' }),
        }),
      ).toHaveAttribute('aria-checked', 'true');

      const behind = categoryRow('Behind HE');
      expect(within(behind).getByText(t('admin.catalog.categories.unlisted'))).toBeInTheDocument();
      expect(within(behind).getByText(t('admin.common.inactive'))).toBeInTheDocument();
      expect(
        within(behind).getByRole('switch', {
          name: t('admin.catalog.categories.toggleActive', { name: 'Behind HE' }),
        }),
      ).toHaveAttribute('aria-checked', 'false');

      // The list is asked in the admin language; the side panel waits for a pick.
      expect(
        calls('/api/v1/admin/categories', 'GET').map(({ url }) => url.searchParams.get('lang')),
      ).toEqual(['he']);
      expect(screen.getByText(t('admin.catalog.categories.panelHint'))).toBeInTheDocument();

      await user.click(tab('packages'));

      const mini = await findPackageCard('Mini HE');
      expect(router.state.location.search).toBe('?tab=packages');
      expect(tab('packages')).toHaveAttribute('aria-selected', 'true');
      // Intl separates the amount and the sign with a non-breaking space, which the DOM matcher collapses.
      const price = formatPackagePrice(750, 'he').replace(/\s+/g, ' ');
      expect(within(mini).getByText(price)).toBeInTheDocument();
      expect(mini).toHaveTextContent(t('admin.catalog.packages.duration', { count: 30 }));
      expect(mini).toHaveTextContent(t('admin.catalog.packages.includedPhotos', { count: 10 }));
      expect(within(mini).getByText(t('admin.common.active'))).toBeInTheDocument();
      expect(
        within(packageCard('Classic HE')).getByText(t('admin.catalog.packages.highlighted')),
      ).toBeInTheDocument();
      expect(screen.queryByText('Chalaka HE')).not.toBeInTheDocument();
    },
    testTimeout,
  );

  it(
    'opens the packages tab directly from ?tab=packages and loads only that tab',
    async () => {
      renderAt('/admin/catalog?tab=packages');

      expect(await findPackageCard('Mini HE')).toBeInTheDocument();
      expect(tab('packages')).toHaveAttribute('aria-selected', 'true');
      expect(screen.queryByText('Chalaka HE')).not.toBeInTheDocument();
      expect(calls('/api/v1/admin/packages', 'GET')).toHaveLength(1);
      expect(calls('/api/v1/admin/categories', 'GET')).toHaveLength(0);
    },
    testTimeout,
  );

  it(
    'creates a category: the slug follows the English name and the POST carries the typed fields',
    async () => {
      renderAt('/admin/catalog');
      await findCategoryRow('Chalaka HE');

      await user.click(screen.getByRole('button', { name: t('admin.catalog.categories.add') }));
      expect(
        await screen.findByRole('heading', {
          level: 2,
          name: t('admin.catalog.categories.newTitle'),
        }),
      ).toBeInTheDocument();

      await user.type(
        screen.getByLabelText(t('admin.catalog.categories.fields.nameHe')),
        'Family HE',
      );
      await user.type(
        screen.getByLabelText(t('admin.catalog.categories.fields.nameEn')),
        'Family & Siblings',
      );
      expect(screen.getByLabelText(t('admin.catalog.categories.fields.slug'))).toHaveValue(
        'family-siblings',
      );
      await user.type(
        screen.getByLabelText(t('admin.catalog.categories.fields.descriptionHe')),
        'Parents and kids',
      );
      await user.click(
        screen.getByRole('checkbox', { name: t('admin.catalog.categories.fields.isListed') }),
      );
      // A new category has no photos, so the cover picker only explains itself.
      expect(
        screen.getByText(t('admin.catalog.categories.fields.coverNewHint')),
      ).toBeInTheDocument();

      await user.click(screen.getByRole('button', { name: t('admin.common.save') }));

      await waitFor(() => expect(calls('/api/v1/admin/categories', 'POST')).toHaveLength(1));
      expect(calls('/api/v1/admin/categories', 'POST')[0]!.body).toEqual({
        slug: 'family-siblings',
        nameHe: 'Family HE',
        nameEn: 'Family & Siblings',
        descriptionHe: 'Parents and kids',
        descriptionEn: '',
        isActive: true,
        isListed: false,
      });
      expect(
        await screen.findByText(t('admin.catalog.categories.created'), undefined, findTimeout),
      ).toBeInTheDocument();
      expect(
        screen.queryByRole('heading', { level: 2, name: t('admin.catalog.categories.newTitle') }),
      ).not.toBeInTheDocument();
    },
    testTimeout,
  );

  it(
    'switches a category off through PATCH',
    async () => {
      renderAt('/admin/catalog');
      await findCategoryRow('Outdoor HE');

      await user.click(
        screen.getByRole('switch', {
          name: t('admin.catalog.categories.toggleActive', { name: 'Outdoor HE' }),
        }),
      );

      await waitFor(() => expect(calls(/\/active$/, 'PATCH')).toHaveLength(1));
      const [call] = calls(/\/active$/, 'PATCH');
      expect(call!.url.pathname).toBe(`/api/v1/admin/categories/${ids.outdoor}/active`);
      expect(call!.body).toEqual({ isActive: false });
    },
    testTimeout,
  );

  it(
    'moves a category down with the button and persists the whole order',
    async () => {
      renderAt('/admin/catalog');
      await findCategoryRow('Chalaka HE');

      await user.click(
        screen.getByRole('button', { name: t('admin.common.moveDown', { item: 'Chalaka HE' }) }),
      );

      await waitFor(() => expect(calls('/api/v1/admin/categories/reorder', 'PUT')).toHaveLength(1));
      expect(calls('/api/v1/admin/categories/reorder', 'PUT')[0]!.body).toEqual([
        { id: ids.outdoor, sortOrder: 0 },
        { id: ids.chalaka, sortOrder: 1 },
        { id: ids.behind, sortOrder: 2 },
      ]);
    },
    testTimeout,
  );

  it(
    'opens the edit form with the published photos as cover options and explains a refused delete',
    async () => {
      renderAt('/admin/catalog');
      await findCategoryRow('Chalaka HE');

      await user.click(
        screen.getByRole('button', {
          name: t('admin.catalog.categories.editAria', { name: 'Chalaka HE' }),
        }),
      );

      const editTitle = t('admin.catalog.categories.editTitle', { name: 'Chalaka HE' });
      expect(await screen.findByRole('heading', { level: 2, name: editTitle })).toBeInTheDocument();
      expect(screen.getByLabelText(t('admin.catalog.categories.fields.nameEn'))).toHaveValue(
        'Chalaka',
      );
      expect(screen.getByLabelText(t('admin.catalog.categories.fields.slug'))).toHaveAttribute(
        'readonly',
      );
      // The active flag belongs to the row switch; the edit form does not repeat it.
      expect(
        screen.queryByRole('checkbox', { name: t('admin.catalog.categories.fields.isActive') }),
      ).not.toBeInTheDocument();

      // The cover options: "none" plus the published photos of this category only.
      expect(
        await screen.findByRole('radio', { name: 'Smiling toddler' }, findTimeout),
      ).toHaveAttribute('aria-checked', 'false');
      expect(screen.getByRole('radio', { name: 'Cake' })).toBeInTheDocument();
      expect(
        screen.getByRole('radio', { name: t('admin.catalog.categories.fields.coverNone') }),
      ).toHaveAttribute('aria-checked', 'true');
      const photosRequest = calls('/api/v1/admin/photos', 'GET')[0]!.url;
      expect(photosRequest.searchParams.get('category')).toBe('chalaka');
      expect(photosRequest.searchParams.get('status')).toBe('Published');

      await user.click(screen.getByRole('button', { name: t('admin.common.delete') }));
      const dialog = await screen.findByRole('dialog');
      expect(
        within(dialog).getByText(t('admin.catalog.categories.deleteTitle')),
      ).toBeInTheDocument();

      await user.click(within(dialog).getByRole('button', { name: t('admin.common.delete') }));

      expect(
        await screen.findByText(
          t('admin.catalog.errors.category.has_photos'),
          undefined,
          findTimeout,
        ),
      ).toBeInTheDocument();
      expect(calls(new RegExp(`/${ids.chalaka}$`), 'DELETE')).toHaveLength(1);
      await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
      expect(screen.getByRole('heading', { level: 2, name: editTitle })).toBeInTheDocument();
    },
    testTimeout,
  );

  it(
    'saves a package with two included lines through PUT, in the order shown',
    async () => {
      renderAt('/admin/catalog?tab=packages');
      await findPackageCard('Mini HE');

      await user.click(
        screen.getByRole('button', {
          name: t('admin.catalog.packages.editAria', { name: 'Mini HE' }),
        }),
      );
      expect(
        await screen.findByRole('heading', {
          level: 2,
          name: t('admin.catalog.packages.editTitle', { name: 'Mini HE' }),
        }),
      ).toBeInTheDocument();
      expect(screen.getByLabelText(t('admin.catalog.packages.fields.priceIls'))).toHaveValue(750);
      expect(screen.getByLabelText(t('admin.catalog.packages.fields.slug'))).toHaveAttribute(
        'readonly',
      );
      expect(screen.getAllByLabelText(t('admin.catalog.packages.fields.featureHe'))).toHaveLength(
        1,
      );

      await user.click(
        screen.getByRole('button', { name: t('admin.catalog.packages.fields.addFeature') }),
      );
      const heInputs = screen.getAllByLabelText(t('admin.catalog.packages.fields.featureHe'));
      const enInputs = screen.getAllByLabelText(t('admin.catalog.packages.fields.featureEn'));
      expect(heInputs).toHaveLength(2);
      await user.type(heInputs[1]!, 'Printed album HE');
      await user.type(enInputs[1]!, 'Printed album');

      // Moving the new line to the top changes the saved order: the list order is the sort order.
      await user.click(
        screen.getByRole('button', {
          name: t('admin.common.moveUp', {
            item: t('admin.catalog.packages.fields.featureLabel', { index: 2 }),
          }),
        }),
      );
      await user.click(screen.getByRole('button', { name: t('admin.common.save') }));

      const packagePath = `/api/v1/admin/packages/${ids.mini}`;
      await waitFor(() => expect(calls(packagePath, 'PUT')).toHaveLength(1));
      const body = calls(packagePath, 'PUT')[0]!.body;
      expect(body).toEqual({
        nameHe: 'Mini HE',
        nameEn: 'Mini',
        descriptionHe: '',
        descriptionEn: '',
        priceIls: 750,
        durationMinutes: 30,
        includedPhotos: 10,
        isHighlighted: false,
        features: [
          { textHe: 'Printed album HE', textEn: 'Printed album' },
          { textHe: 'Online gallery HE', textEn: 'Online gallery' },
        ],
      });
      expect(body).not.toHaveProperty('slug');
      expect(
        await screen.findByText(t('admin.catalog.packages.saved'), undefined, findTimeout),
      ).toBeInTheDocument();
    },
    testTimeout,
  );

  it(
    'shows the validation messages of an empty package and never calls the server',
    async () => {
      renderAt('/admin/catalog?tab=packages');
      await findPackageCard('Mini HE');

      await user.click(screen.getByRole('button', { name: t('admin.catalog.packages.add') }));
      await user.click(screen.getByRole('button', { name: t('admin.common.save') }));

      expect(await screen.findAllByText(t('errors.validation.required'))).toHaveLength(2);
      expect(
        screen.getByText(t('admin.catalog.errors.package.price.not_positive')),
      ).toBeInTheDocument();
      expect(
        screen.getByText(t('admin.catalog.errors.package.duration.too_short')),
      ).toBeInTheDocument();
      expect(
        screen.getByText(t('admin.catalog.errors.package.included_photos.too_few')),
      ).toBeInTheDocument();
      expect(screen.getByText(t('admin.catalog.errors.package.slug.invalid'))).toBeInTheDocument();
      expect(calls('/api/v1/admin/packages', 'POST')).toHaveLength(0);
    },
    testTimeout,
  );
});
