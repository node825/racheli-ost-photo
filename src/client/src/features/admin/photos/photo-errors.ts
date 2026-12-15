import type { TFunction } from 'i18next';

import { isApiError } from '@/lib/api-error';

/**
 * The text for a server error code on this screen. Photo codes the shared `errors` namespace does not know
 * (`photo.file.too_large` and friends) live under `admin.photos.errors`; everything else falls back to
 * `errors.<code>`, then to the generic message.
 */
export function photoErrorText(t: TFunction, code: string): string {
  return t(`admin.photos.errors.${code}`, {
    defaultValue: t(`errors.${code}`, { defaultValue: t('errors.unknown') }),
  });
}

/** The text for whatever a mutation rejected with. */
export function photoFailureText(t: TFunction, error: unknown): string {
  return photoErrorText(t, isApiError(error) ? error.errorCode : 'unknown');
}
