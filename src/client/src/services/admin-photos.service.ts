import { request, upload } from '@/api/http-client';
import type { Language } from '@/i18n';
import type {
  PagedPhotos,
  PhotoDto,
  PhotoStatusFilter,
  SetPhotoPublishedRequest,
  SortOrderItem,
  UpdatePhotoRequest,
} from '@/types/api';

/** The server's maximum page size: the admin grid shows a whole category at once. */
export const ADMIN_PHOTOS_PAGE_SIZE = 100;

export interface AdminPhotoListParams {
  categorySlug: string | null;
  status: PhotoStatusFilter;
  page?: number;
  pageSize?: number;
  /** A field name, `-` prefix for descending (`createdAt`, `takenAt`); the default is the manual order. */
  sort?: string;
}

const BASE_PATH = '/api/v1/admin/photos';

function photoPath(id: string): string {
  return `${BASE_PATH}/${encodeURIComponent(id)}`;
}

export const adminPhotosService = {
  /** Every photo, published or not, filtered by category and status. */
  list: (params: AdminPhotoListParams, language: Language, signal?: AbortSignal) =>
    request<PagedPhotos>(BASE_PATH, {
      query: {
        category: params.categorySlug ?? undefined,
        status: params.status,
        page: params.page ?? 1,
        pageSize: params.pageSize ?? ADMIN_PHOTOS_PAGE_SIZE,
        sort: params.sort,
        lang: language,
      },
      signal,
    }),

  /**
   * Uploads 1 to 10 images into one category as a single multipart request: the `categoryId` field plus one
   * `files` entry per file. The server answers 201 with the new photos, every one unpublished.
   */
  upload: (
    categoryId: string,
    files: File[],
    onProgress?: (percent: number) => void,
    signal?: AbortSignal,
  ) => {
    const formData = new FormData();
    formData.append('categoryId', categoryId);

    for (const file of files) {
      formData.append('files', file, file.name);
    }

    return upload<PhotoDto[]>(BASE_PATH, formData, { onProgress, signal });
  },

  update: (id: string, body: UpdatePhotoRequest, language: Language) =>
    request<PhotoDto>(photoPath(id), { method: 'PUT', body, query: { lang: language } }),

  /** Saves a new manual order: every item names its position. */
  reorder: (items: SortOrderItem[]) =>
    request<void>(`${BASE_PATH}/reorder`, { method: 'PUT', body: items }),

  /** Publishing needs an active category; the server answers 409 otherwise. */
  setPublished: (id: string, isPublished: boolean, language: Language) =>
    request<PhotoDto>(`${photoPath(id)}/published`, {
      method: 'PATCH',
      body: { isPublished } satisfies SetPhotoPublishedRequest,
      query: { lang: language },
    }),

  /** Deletes the row and its three WebP variants. */
  remove: (id: string) => request<void>(photoPath(id), { method: 'DELETE' }),
};
