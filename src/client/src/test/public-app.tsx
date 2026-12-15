import { QueryClientProvider } from '@tanstack/react-query';
import { render } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';

import '@/i18n';
import { createQueryClient } from '@/app/providers';
import { routes } from '@/app/router';
import type { PhotoDto } from '@/types/api';

/**
 * Shared pieces for tests that render the public shell through the real routes: fixture DTOs, a JSON
 * `Response` builder and the render helper. Each test file still decides how `fetch` answers.
 */

export const OUTDOOR_CATEGORY_ID = '11111111-1111-4111-8111-111111111111';
export const OUTDOOR_PACKAGE_ID = '33333333-3333-4333-8333-333333333333';
export const STUDIO_PACKAGE_ID = '44444444-4444-4444-8444-444444444444';

export const publicFixtures = {
  settings: {
    photographerName: 'Racheli Ostrov',
    tagline: 'Children in natural light',
    about: 'First paragraph.',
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
    {
      id: OUTDOOR_CATEGORY_ID,
      slug: 'outdoor',
      name: 'Outdoor',
      description: 'Outdoor description',
      nameHe: 'x',
      nameEn: 'Outdoor',
      descriptionHe: 'x',
      descriptionEn: 'x',
      coverPhoto: null,
      publishedPhotoCount: 3,
      totalPhotoCount: 3,
      sortOrder: 0,
      isActive: true,
      isListed: true,
    },
  ],
  packages: [
    publicPackage(OUTDOOR_PACKAGE_ID, 'outdoor', 'Outdoor session', 750, true),
    publicPackage(STUDIO_PACKAGE_ID, 'studio', 'Studio session', 550, false),
  ],
  photos: [photo('a1', 'First'), photo('a2', 'Second'), photo('a3', 'Third')],
  emptyPage: { items: [], page: 1, pageSize: 24, totalCount: 0, totalPages: 0, hasMore: false },
};

export function photo(id: string, alt: string): PhotoDto {
  return {
    id,
    alt,
    altHe: alt,
    altEn: alt,
    width: 1200,
    height: 800,
    dominantColorHex: '#EEE',
    categoryId: OUTDOOR_CATEGORY_ID,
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

function publicPackage(
  id: string,
  slug: string,
  name: string,
  priceIls: number,
  isHighlighted: boolean,
) {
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

/** A JSON response; problem+json for errors, with a server correlation id like the real API sends. */
export function jsonResponse(
  body: unknown,
  status = 200,
  headers: Record<string, string> = {},
): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: {
      'Content-Type': status >= 400 ? 'application/problem+json' : 'application/json',
      'X-Correlation-Id': 'srv-correlation',
      ...headers,
    },
  });
}

/** Renders the whole public app through the real routes at `path` and returns the router. */
export function renderPublicApp(path: string) {
  const router = createMemoryRouter(routes, { initialEntries: [path] });

  render(
    <QueryClientProvider client={createQueryClient()}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );

  return router;
}

export const findTimeout = { timeout: 10_000 };
