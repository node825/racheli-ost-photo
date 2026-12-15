import { QueryClientProvider, type QueryClient } from '@tanstack/react-query';
import { act, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import type { ReactNode } from 'react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { configureHttpClient } from '@/api/http-client';
import { queryKeys } from '@/api/query-keys';
import { createQueryClient } from '@/app/providers';
import { useAdminPhotos, useSetPhotoPublished, useUploadPhotos } from '@/hooks/useAdminPhotos';
import { FakeXmlHttpRequest } from '@/test/fake-xhr';
import type { PagedPhotos, PhotoDto } from '@/types/api';

// The admin photo hooks against a stubbed fetch and a fake XMLHttpRequest: what they ask the server,
// how the upload reports progress, and which caches a mutation invalidates afterwards.

const categoryId = '11111111-1111-4111-8111-111111111111';

function photo(id: string, alt: string): PhotoDto {
  return {
    id,
    alt,
    altHe: alt,
    altEn: alt,
    width: 2000,
    height: 1333,
    dominantColorHex: '#D9C2C8',
    categoryId,
    sortOrder: 1,
    isPublished: false,
    isFeatured: false,
    takenAt: null,
    urls: {
      thumb: `/media/thumb/${id}.webp`,
      medium: `/media/medium/${id}.webp`,
      large: `/media/large/${id}.webp`,
    },
  };
}

const photos = [photo('p1', 'Smiling toddler'), photo('p2', 'Birthday cake')];
const page: PagedPhotos = {
  items: photos,
  page: 1,
  pageSize: 100,
  totalCount: 2,
  totalPages: 1,
  hasMore: false,
};

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

function renderWithClient(ui: ReactNode, queryClient: QueryClient = createQueryClient()) {
  render(<QueryClientProvider client={queryClient}>{ui}</QueryClientProvider>);
  return queryClient;
}

function GridProbe() {
  const { data } = useAdminPhotos({ categorySlug: 'outdoor', status: 'Unpublished' });

  return (
    <ul>
      {data?.items.map((item) => (
        <li key={item.id}>{item.alt}</li>
      ))}
    </ul>
  );
}

function PublishProbe() {
  const publish = useSetPhotoPublished();

  return (
    <div>
      <button type="button" onClick={() => publish.mutate({ id: 'p1', isPublished: true })}>
        publish
      </button>
      {publish.isSuccess && <p>published</p>}
    </div>
  );
}

function UploadProbe() {
  const upload = useUploadPhotos();
  const files = [
    new File(['jpeg bytes'], 'one.jpg', { type: 'image/jpeg' }),
    new File(['jpeg bytes'], 'two.jpg', { type: 'image/jpeg' }),
  ];

  return (
    <div>
      <button type="button" onClick={() => upload.mutate({ categoryId, files })}>
        upload
      </button>
      <p>{`progress ${upload.progress}`}</p>
      {upload.data && <p>{`created ${upload.data.length}`}</p>}
    </div>
  );
}

describe('admin photo hooks', () => {
  const fetchMock = vi.fn<(input: RequestInfo | URL, init?: RequestInit) => Promise<Response>>();
  const user = userEvent.setup();

  beforeEach(() => {
    fetchMock.mockReset();
    vi.stubGlobal('fetch', fetchMock);
    FakeXmlHttpRequest.reset();
    vi.stubGlobal('XMLHttpRequest', FakeXmlHttpRequest);
    configureHttpClient({ getAccessToken: () => 'jwt', onUnauthorized: () => undefined });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    configureHttpClient({ getAccessToken: () => null, onUnauthorized: () => undefined });
  });

  it('useAdminPhotos asks for the filtered grid in the current language and renders it', async () => {
    fetchMock.mockResolvedValue(json(page));

    renderWithClient(<GridProbe />);

    expect(await screen.findByText('Smiling toddler')).toBeInTheDocument();
    expect(screen.getByText('Birthday cake')).toBeInTheDocument();

    const [input, init] = fetchMock.mock.calls[0]!;
    const url = new URL(String(input));
    expect(url.pathname).toBe('/api/v1/admin/photos');
    expect(Object.fromEntries(url.searchParams)).toEqual({
      category: 'outdoor',
      status: 'Unpublished',
      page: '1',
      pageSize: '100',
      lang: 'he',
    });
    expect(new Headers(init?.headers).get('Authorization')).toBe('Bearer jwt');
  });

  it('useSetPhotoPublished patches the photo, then invalidates the admin grid, the public gallery and categories, and the dashboard', async () => {
    fetchMock.mockResolvedValue(json({ ...photos[0]!, isPublished: true }));
    const queryClient = createQueryClient();
    const invalidate = vi.spyOn(queryClient, 'invalidateQueries');

    renderWithClient(<PublishProbe />, queryClient);
    await user.click(screen.getByRole('button', { name: 'publish' }));

    expect(await screen.findByText('published')).toBeInTheDocument();
    const [input, init] = fetchMock.mock.calls[0]!;
    expect(new URL(String(input)).pathname).toBe('/api/v1/admin/photos/p1/published');
    expect(init?.method).toBe('PATCH');
    expect(JSON.parse(String(init?.body))).toEqual({ isPublished: true });

    const invalidated = invalidate.mock.calls.map(([filters]) => filters?.queryKey);
    expect(invalidated).toHaveLength(4);
    expect(invalidated).toEqual(
      expect.arrayContaining([
        queryKeys.admin.photos.all,
        queryKeys.photos.all,
        queryKeys.categories.root,
        ['admin', 'dashboard'],
      ]),
    );
  });

  it('useUploadPhotos sends one multipart request, reports progress and resolves with the created photos', async () => {
    renderWithClient(<UploadProbe />);
    await user.click(screen.getByRole('button', { name: 'upload' }));
    await waitFor(() => expect(FakeXmlHttpRequest.instances).toHaveLength(1));

    const xhr = FakeXmlHttpRequest.last;
    expect(xhr.method).toBe('POST');
    expect(new URL(xhr.url).pathname).toBe('/api/v1/admin/photos');
    expect(xhr.requestHeaders.Authorization).toBe('Bearer jwt');
    const sent = xhr.sentBody as FormData;
    expect(sent.get('categoryId')).toBe(categoryId);
    expect(sent.getAll('files')).toHaveLength(2);

    act(() => xhr.progress(40, 100));
    expect(screen.getByText('progress 40')).toBeInTheDocument();
    act(() => xhr.progress(100, 100));
    expect(screen.getByText('progress 100')).toBeInTheDocument();

    act(() => xhr.respond(201, photos));
    expect(await screen.findByText('created 2')).toBeInTheDocument();
    expect(fetchMock).not.toHaveBeenCalled();
  });
});
