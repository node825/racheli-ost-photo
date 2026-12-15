import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type { TestimonialDto } from '@/types/api';

export const testimonialsService = {
  /** Published testimonials, in display order. */
  list: (language: Language, signal?: AbortSignal) =>
    request<TestimonialDto[]>('/api/v1/testimonials', { query: { lang: language }, signal }),
};
