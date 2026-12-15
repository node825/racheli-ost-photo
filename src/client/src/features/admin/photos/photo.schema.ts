import { z } from 'zod';

import type { PhotoDto, UpdatePhotoRequest } from '@/types/api';

/** `Photo.AltMaxLength` on the server. */
export const PHOTO_ALT_MAX_LENGTH = 200;

// Every message is an i18n key under `errors`; the server's UpdatePhotoValidator uses the same keys, so a
// field error from either side renders the same text next to the same field. The server
// does not require alt text (an upload starts with the category name), so neither does the form.
export const photoSchema = z.object({
  categoryId: z.string().min(1, 'validation.required'),
  // The value of an <input type="date">: yyyy-mm-dd, or empty for "unknown".
  takenAt: z.string(),
  altHe: z.string().trim().max(PHOTO_ALT_MAX_LENGTH, 'validation.too_long'),
  altEn: z.string().trim().max(PHOTO_ALT_MAX_LENGTH, 'validation.too_long'),
  isFeatured: z.boolean(),
});

export type PhotoFormValues = z.infer<typeof photoSchema>;

/** The form's starting values for one photo. */
export function photoFormFrom(photo: PhotoDto): PhotoFormValues {
  return {
    categoryId: photo.categoryId,
    takenAt: photo.takenAt ?? '',
    altHe: photo.altHe,
    altEn: photo.altEn,
    isFeatured: photo.isFeatured,
  };
}

/** The PUT body: an empty date becomes null, as the DTO allows. */
export function toUpdatePhotoRequest(values: PhotoFormValues): UpdatePhotoRequest {
  return {
    categoryId: values.categoryId,
    takenAt: values.takenAt === '' ? null : values.takenAt,
    altHe: values.altHe,
    altEn: values.altEn,
    isFeatured: values.isFeatured,
  };
}

const PHOTO_FIELDS: ReadonlySet<string> = new Set<keyof PhotoFormValues>([
  'categoryId',
  'takenAt',
  'altHe',
  'altEn',
  'isFeatured',
]);

/** True for the field names the server may report errors on; anything else has no place in the form. */
export function isPhotoField(field: string): field is keyof PhotoFormValues {
  return PHOTO_FIELDS.has(field);
}
