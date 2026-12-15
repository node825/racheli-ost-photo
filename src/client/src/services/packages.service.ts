import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type { PackageDto } from '@/types/api';

export const packagesService = {
  /** Active packages with their features, in display order. */
  list: (language: Language, signal?: AbortSignal) =>
    request<PackageDto[]>('/api/v1/packages', { query: { lang: language }, signal }),
};
