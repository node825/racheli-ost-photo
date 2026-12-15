import { z } from 'zod';

import type { CategoryDto, CreateCategoryRequest, UpdateCategoryRequest } from '@/types/api';

/** Mirrors Domain/Common/Slugs.cs: lowercase ASCII letters and digits joined by single dashes, 60 at most. */
export const SLUG_PATTERN = /^[a-z0-9]+(?:-[a-z0-9]+)*$/;
export const SLUG_MAX_LENGTH = 60;

/** Category.NameMaxLength and Category.DescriptionMaxLength in the Domain. */
export const CATEGORY_NAME_MAX_LENGTH = 80;
export const CATEGORY_DESCRIPTION_MAX_LENGTH = 600;

// Every message is an i18n key; the server's CreateCategoryValidator and UpdateCategoryValidator use the
// same codes, so a field error from either side renders the same text next to the same field.
export const slugSchema = z
  .string()
  .trim()
  .max(SLUG_MAX_LENGTH, 'category.slug.invalid')
  .regex(SLUG_PATTERN, 'category.slug.invalid');

const nameSchema = z
  .string()
  .trim()
  .min(1, 'validation.required')
  .max(CATEGORY_NAME_MAX_LENGTH, 'validation.too_long');

const descriptionSchema = z
  .string()
  .trim()
  .max(CATEGORY_DESCRIPTION_MAX_LENGTH, 'validation.too_long');

export const categorySchema = z.object({
  slug: slugSchema,
  nameHe: nameSchema,
  nameEn: nameSchema,
  descriptionHe: descriptionSchema,
  descriptionEn: descriptionSchema,
  isListed: z.boolean(),
  isActive: z.boolean(),
  /** The id of a published photo of the category; the empty string stands for "no cover". */
  coverPhotoId: z.string(),
});

export type CategoryFormValues = z.infer<typeof categorySchema>;

export const emptyCategoryForm: CategoryFormValues = {
  slug: '',
  nameHe: '',
  nameEn: '',
  descriptionHe: '',
  descriptionEn: '',
  isListed: true,
  isActive: true,
  coverPhotoId: '',
};

/** The form values of an existing category, as the edit form starts from them. */
export function categoryFormValues(category: CategoryDto): CategoryFormValues {
  return {
    slug: category.slug,
    nameHe: category.nameHe,
    nameEn: category.nameEn,
    descriptionHe: category.descriptionHe,
    descriptionEn: category.descriptionEn,
    isListed: category.isListed,
    isActive: category.isActive,
    coverPhotoId: category.coverPhoto?.id ?? '',
  };
}

/** The create body: the slug and the active flag are chosen once here (the cover needs published photos first). */
export function toCreateCategoryRequest(values: CategoryFormValues): CreateCategoryRequest {
  return {
    slug: values.slug.trim(),
    nameHe: values.nameHe.trim(),
    nameEn: values.nameEn.trim(),
    descriptionHe: values.descriptionHe.trim(),
    descriptionEn: values.descriptionEn.trim(),
    isActive: values.isActive,
    isListed: values.isListed,
  };
}

/** The update body: the slug is immutable and the active flag has its own endpoint, so neither is here. */
export function toUpdateCategoryRequest(values: CategoryFormValues): UpdateCategoryRequest {
  return {
    nameHe: values.nameHe.trim(),
    nameEn: values.nameEn.trim(),
    descriptionHe: values.descriptionHe.trim(),
    descriptionEn: values.descriptionEn.trim(),
    isListed: values.isListed,
    coverPhotoId: values.coverPhotoId === '' ? null : values.coverPhotoId,
  };
}

/**
 * A slug suggestion from the English name: lower case, every run of other characters becomes one dash,
 * no dash at either end, cut to the server's maximum. "Family & Siblings" gives "family-siblings".
 */
export function slugify(text: string): string {
  return text
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .slice(0, SLUG_MAX_LENGTH)
    .replace(/^-+|-+$/g, '');
}

/** True for the field names the server may report errors on; anything else has no place in the form. */
export function isCategoryField(field: string): field is keyof CategoryFormValues {
  return field in emptyCategoryForm;
}
