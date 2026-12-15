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
  DashboardSummaryDto,
  FaqItemDto,
  FaqSection,
  PagedPhotos,
  PhotoDto,
  SiteSettingsDto,
  TestimonialDto,
} from '@/types/api';

import type { ContentTab } from './ContentPage';

// The Content screen through the real routes: AdminRoot, RequireAuth, AdminLayout, the page, the hooks and
// the HTTP client, with `fetch` replaced by fixture responses. Text is asserted through i18next, never as
// literals. Reordering is driven through the move buttons: jsdom has no real drag and drop.

const t = i18next.t.bind(i18next);
const inAnHour = new Date(Date.now() + 60 * 60 * 1000).toISOString();
const findTimeout = { timeout: 10_000 };

function photo(id: string, alt: string): PhotoDto {
  return {
    id,
    alt,
    altHe: alt,
    altEn: alt,
    width: 2000,
    height: 1333,
    dominantColorHex: '#D9C2C8',
    categoryId: 'c1',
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

const photos = [
  photo('p1', 'Photo one'),
  photo('p2', 'Photo two'),
  photo('p3', 'Photo three'),
  photo('p4', 'Photo four'),
  photo('p5', 'Photo five'),
  photo('p6', 'Photo six'),
];

const photoPage: PagedPhotos = {
  items: photos,
  page: 1,
  pageSize: 100,
  totalCount: photos.length,
  totalPages: 1,
  hasMore: false,
};

const settings: SiteSettingsDto = {
  photographerName: 'Racheli Ostrov (he)',
  tagline: 'Little moments (he)',
  about: 'About me (he)',
  serviceArea: 'Jerusalem (he)',
  phone: '053-1234567',
  whatsAppNumber: '972531234567',
  email: 'hello@example.com',
  instagram: '@racheli',
  photographerNameHe: 'Racheli Ostrov (he)',
  photographerNameEn: 'Racheli Ostrov',
  taglineHe: 'Little moments (he)',
  taglineEn: 'Little moments that stay big',
  aboutHe: 'About me (he)',
  aboutEn: 'About me',
  serviceAreaHe: 'Jerusalem (he)',
  serviceAreaEn: 'Jerusalem and around',
  heroPhotoIds: ['p1', 'p2'],
  heroPhotos: [photos[0]!, photos[1]!],
  backgroundPhotoId: null,
  backgroundPhoto: null,
};

const testimonials: TestimonialDto[] = [
  {
    id: 't1',
    authorName: 'Dana Levi',
    text: 'A wonderful session (he)',
    textHe: 'A wonderful session (he)',
    textEn: 'A wonderful session',
    photoId: null,
    isPublished: true,
    sortOrder: 0,
  },
  {
    id: 't2',
    authorName: 'Yossi Cohen',
    text: 'Great photos (he)',
    textHe: 'Great photos (he)',
    textEn: 'Great photos',
    photoId: 'p1',
    isPublished: false,
    sortOrder: 1,
  },
];

function faqItem(
  id: string,
  section: FaqSection,
  sortOrder: number,
  question: string,
  isActive = true,
): FaqItemDto {
  return {
    id,
    section,
    question,
    answer: `${question} answer`,
    questionHe: question,
    questionEn: question,
    answerHe: `${question} answer`,
    answerEn: `${question} answer`,
    sortOrder,
    isActive,
  };
}

const faqItems: FaqItemDto[] = [
  faqItem('f1', 'Before', 0, 'What to wear?'),
  faqItem('f2', 'Before', 1, 'Can siblings join?'),
  faqItem('f3', 'During', 0, 'What if the child cries?'),
  faqItem('f4', 'After', 0, 'When do we get the photos?', false),
];

const dashboard: DashboardSummaryDto = {
  newRequests: 0,
  requestsThisMonth: 0,
  unpublishedPhotos: 0,
  publishedPhotos: 6,
  totalPhotos: 6,
  latestRequests: [],
};

const health: HealthReport = {
  status: 'Healthy',
  totalDurationMs: 1,
  checks: [],
};

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json' },
  });
}

function parseBody(init?: RequestInit): unknown {
  return init?.body ? (JSON.parse(String(init.body)) as unknown) : null;
}

/** Routes a request to its fixture by path and method, answering writes the way the real API would. */
function answer(url: URL, init?: RequestInit): Response {
  const method = init?.method ?? 'GET';
  const body = parseBody(init);
  const { pathname } = url;

  if (pathname === '/api/v1/admin/site-settings') {
    return json(
      method === 'PUT' ? { ...settings, ...(body as Partial<SiteSettingsDto>) } : settings,
    );
  }

  if (pathname === '/api/v1/admin/testimonials') {
    if (method === 'POST') {
      const request = body as Partial<TestimonialDto>;
      return json(
        { ...testimonials[0]!, ...request, id: 't3', text: request.textHe ?? '', sortOrder: 2 },
        201,
      );
    }

    return json(testimonials);
  }

  if (/^\/api\/v1\/admin\/testimonials\/[^/]+\/published$/.test(pathname) && method === 'PATCH') {
    return json({ ...testimonials[0]!, ...(body as Partial<TestimonialDto>) });
  }

  if (pathname.startsWith('/api/v1/admin/testimonials/') && method === 'DELETE') {
    return new Response(null, { status: 204 });
  }

  if (pathname === '/api/v1/admin/faq/reorder' && method === 'PUT') {
    return new Response(null, { status: 204 });
  }

  if (pathname === '/api/v1/admin/faq') {
    if (method === 'POST') {
      return json({ ...faqItems[0]!, ...(body as Partial<FaqItemDto>), id: 'f5' }, 201);
    }

    return json(faqItems);
  }

  switch (pathname) {
    case '/api/v1/admin/photos':
      return json(photoPage);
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

/** Every call to a path with a method, with the parsed JSON body, in the order they were made. */
function calls(pathname: string, method: string) {
  return fetchMock.mock.calls
    .filter(
      ([input, init]) =>
        (init?.method ?? 'GET') === method && new URL(String(input)).pathname === pathname,
    )
    .map(([input, init]) => ({ url: new URL(String(input)), body: parseBody(init) }));
}

function deleteCalls() {
  return fetchMock.mock.calls.filter(([, init]) => init?.method === 'DELETE');
}

const findTab = (tab: ContentTab) =>
  screen.findByRole('tab', { name: t(`admin.content.tabs.${tab}`) }, findTimeout);
const heroCount = (selected: number) => t('admin.content.settings.heroCount', { selected, max: 4 });
const findHeroPhoto = (name: string, pressed: boolean) =>
  screen.findByRole('button', { name, pressed }, findTimeout);
const photoIn = (heading: string, name: string) =>
  within(screen.getByRole('group', { name: t(heading) })).getByRole('button', { name });
const heroPhoto = (name: string) => photoIn('admin.content.settings.heroHeading', name);
const backgroundPhoto = (name: string) => photoIn('admin.content.settings.backgroundHeading', name);
const saveSettingsButton = () =>
  screen.getByRole('button', { name: t('admin.content.settings.save') });

describe('ContentPage', () => {
  const user = userEvent.setup();

  beforeEach(async () => {
    fetchMock.mockClear();
    vi.stubGlobal('fetch', fetchMock);
    localStorage.clear();
    sessionStorage.clear();
    useAuthStore.getState().signIn({ accessToken: 'jwt', expiresAt: inAnHour }, false);
    useUiStore.setState({ adminLanguage: DEFAULT_LANGUAGE });
    await applyLanguage(DEFAULT_LANGUAGE);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    useAuthStore.getState().signOut();
    document.title = '';
  });

  it('opens the tab named in ?tab=, so the dashboard can deep link to the testimonials', async () => {
    const router = renderAt('/admin/content?tab=testimonials');

    expect(await findTab('testimonials')).toHaveAttribute('aria-selected', 'true');
    expect(await findTab('settings')).toHaveAttribute('aria-selected', 'false');
    expect(await screen.findByText('Dana Levi', undefined, findTimeout)).toBeInTheDocument();
    expect(router.state.location.search).toBe('?tab=testimonials');
    expect(document.title).toBe(t('meta.pageTitle', { page: t('admin.content.pageTitle') }));
  });

  it('starts on the settings tab and writes a tab change to the URL', async () => {
    const router = renderAt('/admin/content');

    expect(await findTab('settings')).toHaveAttribute('aria-selected', 'true');

    await user.click(await findTab('faq'));

    await waitFor(() => expect(router.state.location.search).toBe('?tab=faq'));
    expect(await screen.findByText('What to wear?', undefined, findTimeout)).toBeInTheDocument();
  });

  it('shows the saved settings and sends the edited tagline with the hero ids in order on save', async () => {
    renderAt('/admin/content');

    const tagline = await screen.findByLabelText(
      t('admin.content.settings.taglineHe'),
      undefined,
      findTimeout,
    );
    expect(tagline).toHaveValue(settings.taglineHe);
    expect(screen.getByLabelText(t('admin.content.settings.phone'))).toHaveValue(settings.phone);
    expect(screen.getByLabelText(t('admin.content.settings.whatsAppNumber'))).toHaveValue(
      settings.whatsAppNumber,
    );
    expect(screen.getByLabelText(t('admin.content.settings.aboutEn'))).toHaveValue(
      settings.aboutEn,
    );
    expect(screen.getByLabelText(t('admin.content.settings.photographerNameEn'))).toHaveAttribute(
      'dir',
      'ltr',
    );

    // The two saved hero photos come back selected, in their saved order.
    expect(await findHeroPhoto('Photo one', true)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Photo two', pressed: true })).toBeInTheDocument();
    expect(screen.getByText(heroCount(2))).toBeInTheDocument();

    await user.click(heroPhoto('Photo three'));
    expect(screen.getByText(heroCount(3))).toBeInTheDocument();

    await user.clear(tagline);
    await user.type(tagline, 'New tagline');
    await user.click(saveSettingsButton());

    await waitFor(() => expect(calls('/api/v1/admin/site-settings', 'PUT')).toHaveLength(1));
    const [put] = calls('/api/v1/admin/site-settings', 'PUT');
    expect(put!.url.searchParams.get('lang')).toBe('he');
    expect(put!.body).toEqual({
      photographerNameHe: settings.photographerNameHe,
      photographerNameEn: settings.photographerNameEn,
      taglineHe: 'New tagline',
      taglineEn: settings.taglineEn,
      phone: settings.phone,
      whatsAppNumber: settings.whatsAppNumber,
      email: settings.email,
      instagram: settings.instagram,
      serviceAreaHe: settings.serviceAreaHe,
      serviceAreaEn: settings.serviceAreaEn,
      aboutHe: settings.aboutHe,
      aboutEn: settings.aboutEn,
      heroPhotoIds: ['p1', 'p2', 'p3'],
      backgroundPhotoId: null,
    });
    expect(await screen.findByText(t('admin.content.settings.saved'))).toBeInTheDocument();
  });

  it('sends the chosen background photo, and none again after a second click', async () => {
    renderAt('/admin/content');
    await findHeroPhoto('Photo one', true);

    await user.click(backgroundPhoto('Photo three'));
    expect(backgroundPhoto('Photo three')).toHaveAttribute('aria-pressed', 'true');
    await user.click(saveSettingsButton());

    await waitFor(() => expect(calls('/api/v1/admin/site-settings', 'PUT')).toHaveLength(1));
    expect(calls('/api/v1/admin/site-settings', 'PUT')[0]!.body).toMatchObject({
      heroPhotoIds: ['p1', 'p2'],
      backgroundPhotoId: 'p3',
    });

    await user.click(backgroundPhoto('Photo three'));
    expect(backgroundPhoto('Photo three')).toHaveAttribute('aria-pressed', 'false');
  });

  it('refuses a fifth hero photo on the spot and says why', async () => {
    renderAt('/admin/content');
    await findHeroPhoto('Photo one', true);

    await user.click(heroPhoto('Photo three'));
    await user.click(heroPhoto('Photo four'));
    expect(screen.getByText(heroCount(4))).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();

    await user.click(heroPhoto('Photo five'));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      t('admin.content.settings.heroMax', { max: 4 }),
    );
    expect(heroPhoto('Photo five')).toHaveAttribute('aria-pressed', 'false');
    expect(screen.getByText(heroCount(4))).toBeInTheDocument();
    expect(calls('/api/v1/admin/site-settings', 'PUT')).toHaveLength(0);
  });

  it('refuses to save a single hero photo with the same code the server would return', async () => {
    renderAt('/admin/content');

    await user.click(await findHeroPhoto('Photo two', true));
    expect(screen.getByText(heroCount(1))).toBeInTheDocument();

    await user.click(saveSettingsButton());

    expect(
      await screen.findByText(t('admin.content.errors.settings.hero.count_invalid')),
    ).toBeInTheDocument();
    expect(calls('/api/v1/admin/site-settings', 'PUT')).toHaveLength(0);
  });

  it('adds a testimonial through the editor dialog with a POST', async () => {
    renderAt('/admin/content?tab=testimonials');

    await user.click(
      await screen.findByRole('button', { name: t('admin.content.testimonials.add') }, findTimeout),
    );

    const dialog = await screen.findByRole('dialog');
    expect(
      within(dialog).getByRole('heading', { name: t('admin.content.testimonials.addTitle') }),
    ).toBeInTheDocument();

    await user.type(
      within(dialog).getByLabelText(t('admin.content.testimonials.authorName')),
      'Noa Ben-David',
    );
    await user.type(
      within(dialog).getByLabelText(t('admin.content.testimonials.textHe')),
      'Text in Hebrew',
    );
    await user.type(
      within(dialog).getByLabelText(t('admin.content.testimonials.textEn')),
      'Text in English',
    );
    await user.click(
      within(dialog).getByRole('checkbox', { name: t('admin.content.testimonials.publishNow') }),
    );
    await user.click(within(dialog).getByRole('button', { name: t('admin.common.save') }));

    await waitFor(() => expect(calls('/api/v1/admin/testimonials', 'POST')).toHaveLength(1));
    expect(calls('/api/v1/admin/testimonials', 'POST')[0]!.body).toEqual({
      authorName: 'Noa Ben-David',
      textHe: 'Text in Hebrew',
      textEn: 'Text in English',
      photoId: null,
      isPublished: true,
    });
    expect(await screen.findByText(t('admin.content.testimonials.created'))).toBeInTheDocument();
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  });

  it('toggles the published state of a testimonial with a PATCH', async () => {
    renderAt('/admin/content?tab=testimonials');

    expect(
      await screen.findByText(t('admin.common.unpublished'), undefined, findTimeout),
    ).toBeInTheDocument();

    await user.click(
      screen.getByRole('button', {
        name: t('admin.content.testimonials.unpublishAria', { author: 'Dana Levi' }),
      }),
    );

    await waitFor(() =>
      expect(calls('/api/v1/admin/testimonials/t1/published', 'PATCH')).toHaveLength(1),
    );
    expect(calls('/api/v1/admin/testimonials/t1/published', 'PATCH')[0]!.body).toEqual({
      isPublished: false,
    });
  });

  it('asks before deleting a testimonial, then sends the DELETE', async () => {
    renderAt('/admin/content?tab=testimonials');
    const deleteButton = () =>
      screen.getByRole('button', {
        name: t('admin.content.testimonials.deleteAria', { author: 'Dana Levi' }),
      });

    await screen.findByText('Dana Levi', undefined, findTimeout);
    await user.click(deleteButton());

    let dialog = await screen.findByRole('dialog');
    expect(
      within(dialog).getByRole('heading', { name: t('admin.content.testimonials.deleteTitle') }),
    ).toBeInTheDocument();
    expect(
      within(dialog).getByText(t('admin.content.testimonials.deleteText', { author: 'Dana Levi' })),
    ).toBeInTheDocument();

    // Cancelling closes the dialog and sends nothing.
    await user.click(within(dialog).getByRole('button', { name: t('admin.common.cancel') }));
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(deleteCalls()).toHaveLength(0);

    await user.click(deleteButton());
    dialog = await screen.findByRole('dialog');
    await user.click(within(dialog).getByRole('button', { name: t('admin.common.delete') }));

    await waitFor(() => expect(calls('/api/v1/admin/testimonials/t1', 'DELETE')).toHaveLength(1));
    expect(await screen.findByText(t('admin.content.testimonials.deleted'))).toBeInTheDocument();
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  });

  it('groups the FAQ by section and sends that section order when a question moves down', async () => {
    renderAt('/admin/content?tab=faq');

    const before = await screen.findByRole(
      'region',
      { name: t('faq.sections.Before') },
      findTimeout,
    );
    const during = screen.getByRole('region', { name: t('faq.sections.During') });
    const after = screen.getByRole('region', { name: t('faq.sections.After') });
    expect(within(before).getByText('What to wear?')).toBeInTheDocument();
    expect(within(before).getByText('Can siblings join?')).toBeInTheDocument();
    expect(within(during).getByText('What if the child cries?')).toBeInTheDocument();
    expect(within(after).getByText(t('admin.common.inactive'))).toBeInTheDocument();
    expect(
      within(before).getByRole('button', {
        name: t('admin.common.moveUp', { item: 'What to wear?' }),
      }),
    ).toBeDisabled();

    await user.click(
      within(before).getByRole('button', {
        name: t('admin.common.moveDown', { item: 'What to wear?' }),
      }),
    );

    await waitFor(() => expect(calls('/api/v1/admin/faq/reorder', 'PUT')).toHaveLength(1));
    expect(calls('/api/v1/admin/faq/reorder', 'PUT')[0]!.body).toEqual([
      { id: 'f2', sortOrder: 0 },
      { id: 'f1', sortOrder: 1 },
    ]);
  });

  it('adds a question to a section through the editor dialog with a POST', async () => {
    renderAt('/admin/content?tab=faq');

    const during = await screen.findByRole(
      'region',
      { name: t('faq.sections.During') },
      findTimeout,
    );
    await user.click(
      within(during).getByRole('button', {
        name: t('admin.content.faq.addToSection', { section: t('faq.sections.During') }),
      }),
    );

    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getByLabelText(t('admin.content.faq.section'))).toHaveValue('During');

    await user.type(within(dialog).getByLabelText(t('admin.content.faq.questionHe')), 'Q he');
    await user.type(within(dialog).getByLabelText(t('admin.content.faq.questionEn')), 'Q en');
    await user.type(within(dialog).getByLabelText(t('admin.content.faq.answerHe')), 'A he');
    await user.type(within(dialog).getByLabelText(t('admin.content.faq.answerEn')), 'A en');
    await user.click(within(dialog).getByRole('button', { name: t('admin.common.save') }));

    await waitFor(() => expect(calls('/api/v1/admin/faq', 'POST')).toHaveLength(1));
    expect(calls('/api/v1/admin/faq', 'POST')[0]!.body).toEqual({
      section: 'During',
      questionHe: 'Q he',
      questionEn: 'Q en',
      answerHe: 'A he',
      answerEn: 'A en',
      isActive: true,
    });
    expect(await screen.findByText(t('admin.content.faq.created'))).toBeInTheDocument();
  });
});
