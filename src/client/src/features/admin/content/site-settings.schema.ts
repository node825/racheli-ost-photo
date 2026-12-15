import { z } from 'zod';

import { ISRAELI_PHONE } from '@/schemas/booking-request.schema';
import type { SiteSettingsDto, UpdateSiteSettingsRequest } from '@/types/api';

/** Mirrors the server's digits-only international pattern for wa.me links (Patterns.InternationalDigits). */
export const INTERNATIONAL_DIGITS = /^\d{10,15}$/;

/** The home page hero shows two to four photos; no photo at all is allowed while nothing is published yet. */
export const HERO_PHOTOS_MIN = 2;
export const HERO_PHOTOS_MAX = 4;

/** The rule SiteSettings.SetHeroPhotos enforces on the server, so the form can refuse the same selections. */
export function isHeroCountValid(count: number): boolean {
  return count === 0 || (count >= HERO_PHOTOS_MIN && count <= HERO_PHOTOS_MAX);
}

// Every message is an error code: the shared ones live under `errors`, the settings-specific ones the
// server emits under `admin.content.errors` (see form-errors.ts). Lengths and patterns mirror
// UpdateSiteSettingsValidator and Domain/SiteSettings/SiteSettings.cs.
export const siteSettingsSchema = z.object({
  photographerNameHe: z
    .string()
    .trim()
    .min(1, 'validation.required')
    .max(80, 'validation.too_long'),
  photographerNameEn: z
    .string()
    .trim()
    .min(1, 'validation.required')
    .max(80, 'validation.too_long'),
  taglineHe: z.string().trim().max(200, 'validation.too_long'),
  taglineEn: z.string().trim().max(200, 'validation.too_long'),
  phone: z
    .string()
    .trim()
    .min(1, 'validation.required')
    .regex(ISRAELI_PHONE, 'settings.phone.invalid'),
  whatsAppNumber: z
    .string()
    .trim()
    .min(1, 'validation.required')
    .regex(INTERNATIONAL_DIGITS, 'settings.whatsapp.invalid'),
  email: z.union([
    z.literal(''),
    z.string().trim().email('validation.email').max(200, 'validation.too_long'),
  ]),
  instagram: z.string().trim().max(100, 'validation.too_long'),
  serviceAreaHe: z.string().trim().max(200, 'validation.too_long'),
  serviceAreaEn: z.string().trim().max(200, 'validation.too_long'),
  aboutHe: z.string().trim().max(4000, 'validation.too_long'),
  aboutEn: z.string().trim().max(4000, 'validation.too_long'),
  /** Ids of published photos in display order; see isHeroCountValid. */
  heroPhotoIds: z
    .array(z.string())
    .refine((ids) => isHeroCountValid(ids.length), 'settings.hero.count_invalid'),
  /** A published photo shown faded behind the public pages, or null for the plain ground colour. */
  backgroundPhotoId: z.string().nullable(),
});

export type SiteSettingsFormValues = z.infer<typeof siteSettingsSchema>;

/** The editable part of the DTO: both languages of every text, the contact details and the photo ids. */
export function toSiteSettingsForm(settings: SiteSettingsDto): SiteSettingsFormValues {
  return {
    photographerNameHe: settings.photographerNameHe,
    photographerNameEn: settings.photographerNameEn,
    taglineHe: settings.taglineHe,
    taglineEn: settings.taglineEn,
    phone: settings.phone,
    whatsAppNumber: settings.whatsAppNumber,
    email: settings.email,
    instagram: settings.instagram,
    serviceAreaHe: settings.serviceAreaHe,
    serviceAreaEn: settings.serviceAreaEn,
    aboutHe: settings.aboutHe,
    aboutEn: settings.aboutEn,
    heroPhotoIds: [...settings.heroPhotoIds],
    backgroundPhotoId: settings.backgroundPhotoId ?? null,
  };
}

/** The form holds exactly the request's fields; the return type makes the compiler check that stays true. */
export function toUpdateSiteSettingsRequest(
  values: SiteSettingsFormValues,
): UpdateSiteSettingsRequest {
  return { ...values };
}

const SITE_SETTINGS_FIELDS = Object.keys(siteSettingsSchema.shape);

/** True for the field names the server may report errors on; anything else has no place in the form. */
export function isSiteSettingsField(field: string): field is keyof SiteSettingsFormValues {
  return SITE_SETTINGS_FIELDS.includes(field);
}
