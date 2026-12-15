import type { TFunction } from 'i18next';

import { isApiError } from '@/lib/api-error';

/**
 * The booking error codes the admin commands answer with, translated inside `admin.bookings`. Every other
 * code is looked up in the shared `errors` namespace like the rest of the client does.
 */
const BOOKING_ERROR_KEYS: Record<string, string> = {
  'booking.invalid_transition': 'admin.bookings.errors.invalidTransition',
  'booking.not_found': 'admin.bookings.errors.notFound',
};

export function bookingErrorMessage(t: TFunction, error: unknown): string {
  if (!isApiError(error)) {
    return t('errors.unknown');
  }

  const ownKey = BOOKING_ERROR_KEYS[error.errorCode];

  return ownKey ? t(ownKey) : t(`errors.${error.errorCode}`, { defaultValue: t('errors.unknown') });
}
