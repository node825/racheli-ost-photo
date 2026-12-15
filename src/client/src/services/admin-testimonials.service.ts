import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type {
  CreateTestimonialRequest,
  SetTestimonialPublishedRequest,
  TestimonialDto,
  UpdateTestimonialRequest,
} from '@/types/api';

const BASE_PATH = '/api/v1/admin/testimonials';

function testimonialPath(id: string): string {
  return `${BASE_PATH}/${encodeURIComponent(id)}`;
}

export const adminTestimonialsService = {
  /** Every testimonial, published or not, in display order. */
  list: (language: Language, signal?: AbortSignal) =>
    request<TestimonialDto[]>(BASE_PATH, { query: { lang: language }, signal }),

  create: (body: CreateTestimonialRequest, language: Language) =>
    request<TestimonialDto>(BASE_PATH, { method: 'POST', body, query: { lang: language } }),

  /** Texts, author, optional photo and the position in the list. */
  update: (id: string, body: UpdateTestimonialRequest, language: Language) =>
    request<TestimonialDto>(testimonialPath(id), {
      method: 'PUT',
      body,
      query: { lang: language },
    }),

  setPublished: (id: string, isPublished: boolean, language: Language) =>
    request<TestimonialDto>(`${testimonialPath(id)}/published`, {
      method: 'PATCH',
      body: { isPublished } satisfies SetTestimonialPublishedRequest,
      query: { lang: language },
    }),

  remove: (id: string) => request<void>(testimonialPath(id), { method: 'DELETE' }),
};
