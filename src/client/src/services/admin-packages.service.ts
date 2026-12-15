import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type {
  CreatePackageRequest,
  PackageDto,
  SetPackageActiveRequest,
  SortOrderItem,
  UpdatePackageRequest,
} from '@/types/api';

const BASE_PATH = '/api/v1/admin/packages';

function packagePath(id: string): string {
  return `${BASE_PATH}/${encodeURIComponent(id)}`;
}

export const adminPackagesService = {
  /** Every package, active or not, with its features. */
  list: (language: Language, signal?: AbortSignal) =>
    request<PackageDto[]>(BASE_PATH, { query: { lang: language }, signal }),

  /** The slug is chosen once here; a taken slug answers 409. Features are sent as a whole list. */
  create: (body: CreatePackageRequest, language: Language) =>
    request<PackageDto>(BASE_PATH, { method: 'POST', body, query: { lang: language } }),

  /** Replaces the texts, the numbers and the whole features list. */
  update: (id: string, body: UpdatePackageRequest, language: Language) =>
    request<PackageDto>(packagePath(id), { method: 'PUT', body, query: { lang: language } }),

  setActive: (id: string, isActive: boolean, language: Language) =>
    request<PackageDto>(`${packagePath(id)}/active`, {
      method: 'PATCH',
      body: { isActive } satisfies SetPackageActiveRequest,
      query: { lang: language },
    }),

  reorder: (items: SortOrderItem[]) =>
    request<void>(`${BASE_PATH}/reorder`, { method: 'PUT', body: items }),
};
