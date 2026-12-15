import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type { CategoryDto } from '@/types/api';

export const categoriesService = {
  /** Active, listed categories with cover photo and published count. */
  list: (language: Language, signal?: AbortSignal) =>
    request<CategoryDto[]>('/api/v1/categories', { query: { lang: language }, signal }),

  /** One active category by slug; unlisted categories are reachable too. */
  bySlug: (slug: string, language: Language, signal?: AbortSignal) =>
    request<CategoryDto>(`/api/v1/categories/${encodeURIComponent(slug)}`, {
      query: { lang: language },
      signal,
    }),
};
