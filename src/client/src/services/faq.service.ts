import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type { FaqSectionDto } from '@/types/api';

export const faqService = {
  /** Active FAQ items grouped by section: before, during, after. */
  list: (language: Language, signal?: AbortSignal) =>
    request<FaqSectionDto[]>('/api/v1/faq', { query: { lang: language }, signal }),
};
