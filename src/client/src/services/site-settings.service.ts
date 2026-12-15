import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type { SiteSettingsDto } from '@/types/api';

// Services are pure async functions over the HTTP client: no React, unit-testable with a mocked fetch.
export const siteSettingsService = {
  get: (language: Language, signal?: AbortSignal) =>
    request<SiteSettingsDto>('/api/v1/site-settings', { query: { lang: language }, signal }),
};
