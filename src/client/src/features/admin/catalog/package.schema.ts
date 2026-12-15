import type { FieldPath } from 'react-hook-form';
import { z } from 'zod';

import type {
  CreatePackageRequest,
  PackageDto,
  PackageFeatureInput,
  UpdatePackageRequest,
} from '@/types/api';

import { slugSchema } from './category.schema';

/** Package.NameMaxLength, DescriptionMaxLength and MinDurationMinutes; PackageFeature.TextMaxLength. */
export const PACKAGE_NAME_MAX_LENGTH = 80;
export const PACKAGE_DESCRIPTION_MAX_LENGTH = 600;
export const PACKAGE_MIN_DURATION_MINUTES = 15;
export const PACKAGE_FEATURE_TEXT_MAX_LENGTH = 160;
/** PackageFeatureInputsValidator.MaxFeatures on the server. */
export const PACKAGE_MAX_FEATURES = 12;

const WHOLE_NUMBER = /^\d+$/;
/** Shekels with up to two decimals, the precision of the PriceIls column (decimal 18,2). */
const PRICE = /^\d+(?:\.\d{1,2})?$/;

// Every message is an i18n key; the server's PackageRules use the same codes, so a field error from either
// side renders the same text next to the same field. Numbers travel as strings here, as the inputs hold
// them, and become numbers in the request builders below.
const nameSchema = z
  .string()
  .trim()
  .min(1, 'validation.required')
  .max(PACKAGE_NAME_MAX_LENGTH, 'validation.too_long');

const descriptionSchema = z
  .string()
  .trim()
  .max(PACKAGE_DESCRIPTION_MAX_LENGTH, 'validation.too_long');

const featureTextSchema = z
  .string()
  .trim()
  .min(1, 'validation.required')
  .max(PACKAGE_FEATURE_TEXT_MAX_LENGTH, 'validation.too_long');

export const packageFeatureSchema = z.object({
  textHe: featureTextSchema,
  textEn: featureTextSchema,
});

export const packageSchema = z.object({
  slug: slugSchema,
  nameHe: nameSchema,
  nameEn: nameSchema,
  descriptionHe: descriptionSchema,
  descriptionEn: descriptionSchema,
  priceIls: z
    .string()
    .trim()
    .refine((value) => PRICE.test(value) && Number(value) > 0, 'package.price.not_positive'),
  durationMinutes: z
    .string()
    .trim()
    .refine(
      (value) => WHOLE_NUMBER.test(value) && Number(value) >= PACKAGE_MIN_DURATION_MINUTES,
      'package.duration.too_short',
    ),
  includedPhotos: z
    .string()
    .trim()
    .refine(
      (value) => WHOLE_NUMBER.test(value) && Number(value) >= 1,
      'package.included_photos.too_few',
    ),
  isHighlighted: z.boolean(),
  features: z.array(packageFeatureSchema).max(PACKAGE_MAX_FEATURES, 'validation.too_many'),
});

export type PackageFormValues = z.infer<typeof packageSchema>;
export type PackageFeatureFormValues = z.infer<typeof packageFeatureSchema>;

export const emptyPackageFeature: PackageFeatureFormValues = { textHe: '', textEn: '' };

export const emptyPackageForm: PackageFormValues = {
  slug: '',
  nameHe: '',
  nameEn: '',
  descriptionHe: '',
  descriptionEn: '',
  priceIls: '',
  durationMinutes: '',
  includedPhotos: '',
  isHighlighted: false,
  features: [],
};

/** The form values of an existing package; features keep the server's order. */
export function packageFormValues(pkg: PackageDto): PackageFormValues {
  return {
    slug: pkg.slug,
    nameHe: pkg.nameHe,
    nameEn: pkg.nameEn,
    descriptionHe: pkg.descriptionHe,
    descriptionEn: pkg.descriptionEn,
    priceIls: String(pkg.priceIls),
    durationMinutes: String(pkg.durationMinutes),
    includedPhotos: String(pkg.includedPhotos),
    isHighlighted: pkg.isHighlighted,
    features: [...pkg.features]
      .sort((a, b) => a.sortOrder - b.sortOrder)
      .map((feature) => ({ textHe: feature.textHe, textEn: feature.textEn })),
  };
}

/**
 * The features as the API takes them: the list order is the display order (the server numbers them from
 * the array index), which is why `PackageFeatureInput` carries no sortOrder.
 */
function toFeatureInputs(features: PackageFeatureFormValues[]): PackageFeatureInput[] {
  return features.map((feature) => ({
    textHe: feature.textHe.trim(),
    textEn: feature.textEn.trim(),
  }));
}

/** The update body: everything but the slug, which is immutable. */
export function toUpdatePackageRequest(values: PackageFormValues): UpdatePackageRequest {
  return {
    nameHe: values.nameHe.trim(),
    nameEn: values.nameEn.trim(),
    descriptionHe: values.descriptionHe.trim(),
    descriptionEn: values.descriptionEn.trim(),
    priceIls: Number(values.priceIls),
    durationMinutes: Number(values.durationMinutes),
    includedPhotos: Number(values.includedPhotos),
    isHighlighted: values.isHighlighted,
    features: toFeatureInputs(values.features),
  };
}

/** The create body: the update body plus the slug chosen once. */
export function toCreatePackageRequest(values: PackageFormValues): CreatePackageRequest {
  return { slug: values.slug.trim(), ...toUpdatePackageRequest(values) };
}

const FEATURE_FIELD = /^features\.\d+\.(textHe|textEn)$/;

/** True for the paths the server may report errors on, feature lines (`features.2.textEn`) included. */
export function isPackageFieldPath(path: string): path is FieldPath<PackageFormValues> {
  return path in emptyPackageForm || FEATURE_FIELD.test(path);
}
