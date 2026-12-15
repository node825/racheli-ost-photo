import type { TFunction } from 'i18next';

import { isApiError } from '@/lib/api-error';

/**
 * Turns an error code into text. The shared codes live under `errors`; the codes only this screen's
 * commands emit (settings.*, testimonial.*, faq.*) live under `admin.content.errors`. Either way a code
 * from a Zod schema and the same code from the server render the same sentence.
 */
export function errorMessage(t: TFunction, code: string | undefined): string | undefined {
  if (!code) {
    return undefined;
  }

  return t(`errors.${code}`, {
    defaultValue: t(`admin.content.errors.${code}`, {
      defaultValue: t('errors.validation.invalid'),
    }),
  });
}

/**
 * Puts the field errors of a 400 onto the form's own fields. Returns true when the error was handled that
 * way; anything else (a 404, a 409, a 500) is left to the caller to show as a form-level line.
 */
export function applyServerFieldErrors<TField extends string>(
  error: unknown,
  isField: (field: string) => field is TField,
  setError: (field: TField, error: { type: string; message: string }) => void,
): boolean {
  if (!isApiError(error) || !error.isValidation) {
    return false;
  }

  let applied = false;

  for (const [field, codes] of Object.entries(error.fieldErrors)) {
    if (isField(field) && codes[0]) {
      setError(field, { type: 'server', message: codes[0] });
      applied = true;
    }
  }

  return applied;
}

/**
 * The one line for a failure that belongs to no field: the code's text, plus the trace id when the server
 * itself failed, so Racheli can quote it.
 */
export function formErrorMessage(t: TFunction, error: unknown): string {
  if (!isApiError(error)) {
    return t('errors.unknown');
  }

  const text = errorMessage(t, error.errorCode) ?? t('errors.unknown');

  return error.isServerError && error.traceId
    ? `${text} (${t('common.traceId', { traceId: error.traceId })})`
    : text;
}
