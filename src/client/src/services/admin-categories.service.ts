import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type {
  CategoryDto,
  CreateCategoryRequest,
  SetCategoryActiveRequest,
  SortOrderItem,
  UpdateCategoryRequest,
} from '@/types/api';

const BASE_PATH = '/api/v1/admin/categories';

function categoryPath(id: string): string {
  return `${BASE_PATH}/${encodeURIComponent(id)}`;
}

export const adminCategoriesService = {
  /** Every category, active or not, with its total and published photo counts. */
  list: (language: Language, signal?: AbortSignal) =>
    request<CategoryDto[]>(BASE_PATH, { query: { lang: language }, signal }),

  /** The slug is chosen once here and never changes afterwards; a taken slug answers 409. */
  create: (body: CreateCategoryRequest, language: Language) =>
    request<CategoryDto>(BASE_PATH, { method: 'POST', body, query: { lang: language } }),

  /** Names, descriptions, listing and the cover photo, which must be a published photo of the category. */
  update: (id: string, body: UpdateCategoryRequest, language: Language) =>
    request<CategoryDto>(categoryPath(id), { method: 'PUT', body, query: { lang: language } }),

  reorder: (items: SortOrderItem[]) =>
    request<void>(`${BASE_PATH}/reorder`, { method: 'PUT', body: items }),

  setActive: (id: string, isActive: boolean, language: Language) =>
    request<CategoryDto>(`${categoryPath(id)}/active`, {
      method: 'PATCH',
      body: { isActive } satisfies SetCategoryActiveRequest,
      query: { lang: language },
    }),

  /** Refused with 409 `category.has_published_photos` while published photos still sit in it. */
  remove: (id: string) => request<void>(categoryPath(id), { method: 'DELETE' }),
};
