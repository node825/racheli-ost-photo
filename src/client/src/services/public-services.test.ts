import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import '@/i18n';
import { bookingService } from '@/services/booking.service';
import { categoriesService } from '@/services/categories.service';
import { clientLogsService } from '@/services/client-logs.service';
import { faqService } from '@/services/faq.service';
import { packagesService } from '@/services/packages.service';
import { PHOTOS_PAGE_SIZE, photosService } from '@/services/photos.service';
import { siteSettingsService } from '@/services/site-settings.service';
import { testimonialsService } from '@/services/testimonials.service';
import type { CreateBookingRequestCommand, RecordClientLogCommand } from '@/types/api';

// Every public service through the real HTTP client against a recording `fetch`: the URL, the method,
// the query and the JSON body each one sends, and the typed result it hands back.

const API = 'http://localhost:5000';

function json(body: unknown, status = 200): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

const fetchMock = vi.fn<(input: RequestInfo | URL, init?: RequestInit) => Promise<Response>>();

/** The one request the service made: its URL, method, parsed JSON body and headers. */
function sent() {
  expect(fetchMock).toHaveBeenCalledTimes(1);
  const [input, init] = fetchMock.mock.calls[0]!;
  const url = new URL(String(input));

  return {
    url,
    path: `${url.origin}${url.pathname}`,
    query: Object.fromEntries(url.searchParams),
    method: init?.method ?? 'GET',
    body: init?.body === undefined ? undefined : (JSON.parse(String(init.body)) as unknown),
    headers: new Headers(init?.headers),
    signal: init?.signal,
  };
}

describe('public services', () => {
  beforeEach(() => {
    fetchMock.mockReset();
    vi.stubGlobal('fetch', fetchMock);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('photosService.list asks for a category page with the language and the default page size', async () => {
    const page = {
      items: [],
      page: 2,
      pageSize: 24,
      totalCount: 30,
      totalPages: 2,
      hasMore: false,
    };
    fetchMock.mockResolvedValue(json(page));
    const controller = new AbortController();

    const result = await photosService.list(
      { categorySlug: 'outdoor', page: 2 },
      'en',
      controller.signal,
    );

    expect(result).toEqual(page);
    const call = sent();
    expect(call.method).toBe('GET');
    expect(call.path).toBe(`${API}/api/v1/photos`);
    expect(call.query).toEqual({
      category: 'outdoor',
      page: '2',
      pageSize: String(PHOTOS_PAGE_SIZE),
      lang: 'en',
    });
    expect(call.signal).toBe(controller.signal);
    expect(call.headers.get('Accept-Language')).toBe('he');
    expect(call.headers.has('Content-Type')).toBe(false);
  });

  it('photosService.list leaves the category out and starts at page 1 by default', async () => {
    fetchMock.mockResolvedValue(json({ items: [], page: 1 }));

    await photosService.list({}, 'he');

    expect(sent().query).toEqual({ page: '1', pageSize: '24', lang: 'he' });
  });

  it('photosService.featured and byId address their endpoints and escape the id', async () => {
    fetchMock.mockResolvedValueOnce(json([{ id: 'p1' }]));
    expect(await photosService.featured('he')).toEqual([{ id: 'p1' }]);
    expect(sent().url.href).toBe(`${API}/api/v1/photos/featured?lang=he`);

    fetchMock.mockReset();
    fetchMock.mockResolvedValueOnce(json({ id: 'p 2' }));
    expect(await photosService.byId('p 2', 'en')).toEqual({ id: 'p 2' });
    expect(sent().url.href).toBe(`${API}/api/v1/photos/p%202?lang=en`);
  });

  it('categoriesService lists and reads one by slug in the asked language', async () => {
    fetchMock.mockResolvedValueOnce(json([{ slug: 'outdoor' }]));
    expect(await categoriesService.list('en')).toEqual([{ slug: 'outdoor' }]);
    expect(sent().url.href).toBe(`${API}/api/v1/categories?lang=en`);

    fetchMock.mockReset();
    fetchMock.mockResolvedValueOnce(json({ slug: 'outdoor' }));
    expect(await categoriesService.bySlug('outdoor', 'he')).toEqual({ slug: 'outdoor' });
    expect(sent().url.href).toBe(`${API}/api/v1/categories/outdoor?lang=he`);
  });

  it.each([
    ['packagesService.list', '/api/v1/packages', (lang: 'he' | 'en') => packagesService.list(lang)],
    [
      'testimonialsService.list',
      '/api/v1/testimonials',
      (lang: 'he' | 'en') => testimonialsService.list(lang),
    ],
    ['faqService.list', '/api/v1/faq', (lang: 'he' | 'en') => faqService.list(lang)],
    [
      'siteSettingsService.get',
      '/api/v1/site-settings',
      (lang: 'he' | 'en') => siteSettingsService.get(lang),
    ],
  ])('%s sends GET %s?lang=... and returns the JSON', async (_name, path, call) => {
    const payload = { marker: path };
    fetchMock.mockResolvedValue(json(payload));

    const result = await call('en');

    expect(result).toEqual(payload);
    const request = sent();
    expect(request.method).toBe('GET');
    expect(request.path).toBe(`${API}${path}`);
    expect(request.query).toEqual({ lang: 'en' });
    expect(request.body).toBeUndefined();
  });

  it('bookingService.create posts the command as JSON and returns the reference code', async () => {
    const command: CreateBookingRequestCommand = {
      fullName: 'Test Parent',
      phone: '053-1234567',
      email: null,
      packageId: null,
      preferredDate: '2030-01-01',
      childrenCount: 2,
      childrenAges: '3 and 6',
      message: null,
      language: 'He',
    };
    fetchMock.mockResolvedValue(json({ referenceCode: 'RO-1001' }, 201));

    const result = await bookingService.create(command);

    expect(result).toEqual({ referenceCode: 'RO-1001' });
    const request = sent();
    expect(request.method).toBe('POST');
    expect(request.url.href).toBe(`${API}/api/v1/booking-requests`);
    expect(request.body).toEqual(command);
    expect(request.headers.get('Content-Type')).toBe('application/json');
  });

  it('clientLogsService.record posts the entry and resolves to nothing on a 202', async () => {
    const entry: RecordClientLogCommand = {
      level: 'Error',
      message: 'Something broke',
      url: 'http://localhost:5173/he',
      userAgent: 'vitest',
      correlationId: 'corr-1',
      occurredAt: '2026-10-22T07:00:00.000Z',
    };
    fetchMock.mockResolvedValue(new Response(null, { status: 202 }));

    await expect(clientLogsService.record(entry)).resolves.toBeUndefined();

    const request = sent();
    expect(request.method).toBe('POST');
    expect(request.url.href).toBe(`${API}/api/v1/client-logs`);
    expect(request.body).toEqual(entry);
  });
});
