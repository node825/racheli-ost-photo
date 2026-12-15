import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type { DashboardSummaryDto } from '@/types/api';

export const dashboardService = {
  /** Counts for the stat cards and the five latest booking requests; `lang` resolves the localised fields. */
  summary: (language: Language, signal?: AbortSignal) =>
    request<DashboardSummaryDto>('/api/v1/admin/dashboard', { query: { lang: language }, signal }),
};
