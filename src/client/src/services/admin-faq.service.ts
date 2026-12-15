import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type { FaqItemDto, FaqItemRequest, SortOrderItem } from '@/types/api';

const BASE_PATH = '/api/v1/admin/faq';

function faqItemPath(id: string): string {
  return `${BASE_PATH}/${encodeURIComponent(id)}`;
}

export const adminFaqService = {
  /** Every FAQ item, active or not, as a flat list; the public endpoint is the one that groups by section. */
  list: (language: Language, signal?: AbortSignal) =>
    request<FaqItemDto[]>(BASE_PATH, { query: { lang: language }, signal }),

  /** Create and update share one body: section, both questions, both answers and the active flag. */
  create: (body: FaqItemRequest, language: Language) =>
    request<FaqItemDto>(BASE_PATH, { method: 'POST', body, query: { lang: language } }),

  update: (id: string, body: FaqItemRequest, language: Language) =>
    request<FaqItemDto>(faqItemPath(id), { method: 'PUT', body, query: { lang: language } }),

  remove: (id: string) => request<void>(faqItemPath(id), { method: 'DELETE' }),

  reorder: (items: SortOrderItem[]) =>
    request<void>(`${BASE_PATH}/reorder`, { method: 'PUT', body: items }),
};
