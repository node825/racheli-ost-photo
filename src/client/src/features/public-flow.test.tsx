import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import i18next from 'i18next';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import '@/i18n';
import { createQueryClient } from '@/app/providers';
import { routes } from '@/app/router';
import type { Language } from '@/i18n';

// The whole parent flow through the real router, pages, hooks and HTTP
// client, with `fetch` replaced by fixture responses. Text is asserted through i18next, never as literals.

const outdoorId = '11111111-1111-4111-8111-111111111111';
const studioId = '22222222-2222-4222-8222-222222222222';
const outdoorPackageId = '33333333-3333-4333-8333-333333333333';

const fixtures = {
  settings: {
    photographerName: 'Racheli Ostrov',
    tagline: 'Children in natural light',
    about: 'First paragraph.\n\nSecond paragraph.',
    serviceArea: 'Anywhere',
    phone: '053-4199158',
    whatsAppNumber: '972534199158',
    email: 'hello@example.com',
    instagram: 'racheli',
    photographerNameHe: 'x',
    photographerNameEn: 'Racheli Ostrov',
    taglineHe: 'x',
    taglineEn: 'x',
    aboutHe: 'x',
    aboutEn: 'x',
    serviceAreaHe: 'x',
    serviceAreaEn: 'x',
    heroPhotoIds: [],
    heroPhotos: [],
    backgroundPhotoId: null,
    backgroundPhoto: null,
  },
  categories: [
    category(outdoorId, 'outdoor', 'Outdoor', 0),
    category(studioId, 'studio', 'Studio', 1),
  ],
  packages: [
    pkg(outdoorPackageId, 'outdoor', 'Outdoor session', 750, true),
    pkg('44444444-4444-4444-8444-444444444444', 'studio', 'Studio session', 550, false),
  ],
  testimonials: [
    {
      id: 't1',
      authorName: 'A parent',
      text: 'Wonderful.',
      textHe: 'x',
      textEn: 'Wonderful.',
      photoId: null,
      isPublished: true,
      sortOrder: 1,
    },
  ],
  faq: [{ section: 'Before', items: [] }],
  emptyPage: { items: [], page: 1, pageSize: 24, totalCount: 0, totalPages: 0, hasMore: false },
};

function category(id: string, slug: string, name: string, sortOrder: number) {
  return {
    id,
    slug,
    name,
    description: `${name} description`,
    nameHe: 'x',
    nameEn: name,
    descriptionHe: 'x',
    descriptionEn: 'x',
    coverPhoto: null,
    publishedPhotoCount: 0,
    totalPhotoCount: 0,
    sortOrder,
    isActive: true,
    isListed: true,
  };
}

function pkg(id: string, slug: string, name: string, priceIls: number, isHighlighted: boolean) {
  return {
    id,
    slug,
    name,
    description: '',
    nameHe: 'x',
    nameEn: name,
    descriptionHe: '',
    descriptionEn: '',
    priceIls,
    durationMinutes: 60,
    includedPhotos: 15,
    sortOrder: 1,
    isActive: true,
    isHighlighted,
    isSample: false,
    features: [{ id: `${id}-f`, text: '15 edited photos', textHe: 'x', textEn: 'x', sortOrder: 0 }],
  };
}

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json', 'X-Correlation-Id': 'test-correlation' },
  });
}

/** Routes a request to its fixture by path and method, like the real API would answer. */
function answer(url: URL, init?: RequestInit): Response {
  if (url.pathname === '/api/v1/booking-requests' && init?.method === 'POST') {
    return json({ referenceCode: 'RO-1001' }, 201);
  }

  switch (url.pathname) {
    case '/api/v1/site-settings':
      return json(fixtures.settings);
    case '/api/v1/categories':
      return json(fixtures.categories);
    case '/api/v1/categories/outdoor':
      return json(fixtures.categories[0]);
    case '/api/v1/photos/featured':
      return json([]);
    case '/api/v1/photos':
      return json(fixtures.emptyPage);
    case '/api/v1/packages':
      return json(fixtures.packages);
    case '/api/v1/testimonials':
      return json(fixtures.testimonials);
    case '/api/v1/faq':
      return json(fixtures.faq);
    default:
      return json({ status: 404, errorCode: 'resource.not_found', traceId: 'test' }, 404);
  }
}

const fetchMock = vi.fn((input: RequestInfo | URL, init?: RequestInit) =>
  Promise.resolve(answer(new URL(String(input)), init)),
);

function renderApp(language: Language) {
  const router = createMemoryRouter(routes, { initialEntries: [`/${language}`] });

  render(
    <QueryClientProvider client={createQueryClient()}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );

  return router;
}

function bookingPost() {
  const call = fetchMock.mock.calls.find(
    ([input, init]) =>
      String(input).includes('/api/v1/booking-requests') && init?.method === 'POST',
  );

  return call ? (JSON.parse(String(call[1]?.body)) as Record<string, unknown>) : null;
}

const findTimeout = { timeout: 10_000 };

describe.each<Language>(['he', 'en'])('public flow in %s', (language) => {
  beforeEach(() => {
    fetchMock.mockClear();
    vi.stubGlobal('fetch', fetchMock);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    document.title = '';
  });

  it('walks Home, Category, Packages and Booking through to the thank-you state', async () => {
    const user = userEvent.setup();
    const t = i18next.getFixedT(language);
    const router = renderApp(language);

    // Home: the hero headline renders and the document direction follows the language.
    const hero = await screen.findByRole('heading', { level: 1 }, findTimeout);
    expect(hero).toHaveTextContent(
      t('home.title')
        .replace(/[[\]*]/g, '')
        .replace('\n', ''),
    );
    await waitFor(() =>
      expect(document.documentElement.dir).toBe(language === 'he' ? 'rtl' : 'ltr'),
    );
    expect(document.documentElement.lang).toBe(language);

    // Category: the first category card opens its gallery page.
    const [outdoorCard] = await screen.findAllByRole('link', { name: /^Outdoor/ }, findTimeout);
    await user.click(outdoorCard!);
    expect(
      await screen.findByText(t('category.empty'), undefined, findTimeout),
    ).toBeInTheDocument();
    expect(router.state.location.pathname).toBe(`/${language}/gallery/outdoor`);
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Outdoor');

    // Packages: the CTA band at the bottom of the category page leads there.
    await user.click(screen.getByRole('link', { name: t('category.ctaButton') }));
    expect(
      await screen.findByText(t('packages.popular'), undefined, findTimeout),
    ).toBeInTheDocument();
    expect(router.state.location.pathname).toBe(`/${language}/packages`);

    // Booking: choosing the highlighted package preselects it in the form.
    await user.click(
      screen.getByRole('link', { name: t('packages.choose', { name: 'Outdoor session' }) }),
    );
    const submit = await screen.findByRole('button', { name: t('booking.submit') }, findTimeout);
    expect(router.state.location.pathname).toBe(`/${language}/booking`);
    const packageSelect = screen.getByLabelText(t('booking.fields.package')) as HTMLSelectElement;
    expect(packageSelect.value).toBe(outdoorPackageId);

    // Client validation first: an invalid phone never reaches the server.
    await user.type(screen.getByLabelText(t('booking.fields.fullName')), 'Test Parent');
    await user.type(screen.getByLabelText(t('booking.fields.phone')), '12345');
    await user.click(submit);
    expect(await screen.findByText(t('errors.booking.phone.invalid'))).toBeInTheDocument();
    expect(bookingPost()).toBeNull();

    // A valid phone submits and the thank-you state shows the reference code from the server.
    await user.clear(screen.getByLabelText(t('booking.fields.phone')));
    await user.type(screen.getByLabelText(t('booking.fields.phone')), '053-1234567');
    await user.click(submit);

    const thanks = await screen.findByRole('status', undefined, findTimeout);
    expect(
      within(thanks).getByText(t('booking.thanksText', { reference: 'RO-1001' })),
    ).toBeInTheDocument();
    expect(bookingPost()).toMatchObject({
      fullName: 'Test Parent',
      phone: '053-1234567',
      packageId: outdoorPackageId,
      language: language === 'he' ? 'He' : 'En',
    });
  }, 30_000);
});
