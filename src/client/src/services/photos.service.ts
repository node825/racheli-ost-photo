import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type { PagedPhotos, PhotoDto } from '@/types/api';

export const PHOTOS_PAGE_SIZE = 24;

export interface PhotoListParams {
  categorySlug?: string | null;
  page?: number;
  pageSize?: number;
}

export const photosService = {
  /** Published photos, optionally by category, paged. */
  list: (params: PhotoListParams, language: Language, signal?: AbortSignal) =>
    request<PagedPhotos>('/api/v1/photos', {
      query: {
        category: params.categorySlug ?? undefined,
        page: params.page ?? 1,
        pageSize: params.pageSize ?? PHOTOS_PAGE_SIZE,
        lang: language,
      },
      signal,
    }),

  /** Published, featured photos for the home page hero. */
  featured: (language: Language, signal?: AbortSignal) =>
    request<PhotoDto[]>('/api/v1/photos/featured', { query: { lang: language }, signal }),

  byId: (id: string, language: Language, signal?: AbortSignal) =>
    request<PhotoDto>(`/api/v1/photos/${encodeURIComponent(id)}`, {
      query: { lang: language },
      signal,
    }),
};
