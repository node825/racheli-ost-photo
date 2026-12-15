import { z } from 'zod';

import type {
  CreateTestimonialRequest,
  TestimonialDto,
  UpdateTestimonialRequest,
} from '@/types/api';

// Every message is an error code under `errors`; the server's validators use the same codes, so a field
// error from either side renders the same text next to the same field. Lengths mirror
// Domain/Testimonials/Testimonial.cs.
export const testimonialSchema = z.object({
  authorName: z.string().trim().min(1, 'validation.required').max(80, 'validation.too_long'),
  textHe: z.string().trim().min(1, 'validation.required').max(1000, 'validation.too_long'),
  textEn: z.string().trim().min(1, 'validation.required').max(1000, 'validation.too_long'),
  /** The chosen published photo, or an empty string for none (sent as null). */
  photoId: z.string(),
  /** Create only: whether the testimonial goes live right away. */
  isPublished: z.boolean(),
  /** Update only: the position in the list, as the number input holds it. */
  sortOrder: z.string().regex(/^\d+$/, 'validation.out_of_range'),
});

export type TestimonialFormValues = z.infer<typeof testimonialSchema>;

export const emptyTestimonialForm: TestimonialFormValues = {
  authorName: '',
  textHe: '',
  textEn: '',
  photoId: '',
  isPublished: false,
  sortOrder: '0',
};

export function toTestimonialForm(testimonial: TestimonialDto): TestimonialFormValues {
  return {
    authorName: testimonial.authorName,
    textHe: testimonial.textHe,
    textEn: testimonial.textEn,
    photoId: testimonial.photoId ?? '',
    isPublished: testimonial.isPublished,
    sortOrder: String(testimonial.sortOrder),
  };
}

export function toCreateTestimonialRequest(
  values: TestimonialFormValues,
): CreateTestimonialRequest {
  return {
    authorName: values.authorName,
    textHe: values.textHe,
    textEn: values.textEn,
    photoId: values.photoId === '' ? null : values.photoId,
    isPublished: values.isPublished,
  };
}

/** Publishing is a separate PATCH on the server, so the update body carries the position instead. */
export function toUpdateTestimonialRequest(
  values: TestimonialFormValues,
): UpdateTestimonialRequest {
  return {
    authorName: values.authorName,
    textHe: values.textHe,
    textEn: values.textEn,
    photoId: values.photoId === '' ? null : values.photoId,
    sortOrder: Number(values.sortOrder),
  };
}

const TESTIMONIAL_FIELDS = Object.keys(testimonialSchema.shape);

/** True for the field names the server may report errors on; anything else has no place in the form. */
export function isTestimonialField(field: string): field is keyof TestimonialFormValues {
  return TESTIMONIAL_FIELDS.includes(field);
}
