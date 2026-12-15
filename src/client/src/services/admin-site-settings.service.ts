import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type { SiteSettingsDto, UpdateSiteSettingsRequest } from '@/types/api';

const BASE_PATH = '/api/v1/admin/site-settings';

export const adminSiteSettingsService = {
  /** The same DTO the public site reads, including the raw He/En pairs the editor needs. */
  get: (language: Language, signal?: AbortSignal) =>
    request<SiteSettingsDto>(BASE_PATH, { query: { lang: language }, signal }),

  /** Replaces every setting at once; `heroPhotoIds` must name 2 to 4 published photos. */
  update: (body: UpdateSiteSettingsRequest, language: Language) =>
    request<SiteSettingsDto>(BASE_PATH, { method: 'PUT', body, query: { lang: language } }),
};
