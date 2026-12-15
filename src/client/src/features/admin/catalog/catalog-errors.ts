import { useTranslation } from 'react-i18next';

import { isApiError } from '@/lib/api-error';

/**
 * Text for an error code: the shared `errors` namespace first, then the catalog-only codes under
 * `admin.catalog.errors` (slug rules, "has photos", package numbers), then the generic line.
 */
export function useCatalogErrorText(): (code: string) => string {
  const { t } = useTranslation();
  return (code) => t([`errors.${code}`, `admin.catalog.errors.${code}`, 'errors.unknown']);
}

export interface Failure {
  code: string;
  /** Field name to codes, as the server's ProblemDetails `errors` carried them. */
  fieldErrors: Record<string, string[]>;
  isValidation: boolean;
}

/** Reads a failed mutation; anything that is not an ApiError (a bug, a cancelled request) reads as unknown. */
export function describeFailure(error: unknown): Failure {
  if (isApiError(error)) {
    return {
      code: error.errorCode,
      fieldErrors: error.fieldErrors,
      isValidation: error.isValidation,
    };
  }

  return { code: 'unknown', fieldErrors: {}, isValidation: false };
}

/**
 * The server names fields as C# properties (`NameHe`, `Features[1].TextEn`); the form knows them as
 * React Hook Form paths (`nameHe`, `features.1.textEn`).
 */
export function serverFieldPath(field: string): string {
  return field
    .replace(/\[(\d+)\]/g, '.$1')
    .split('.')
    .map((segment) => (segment ? segment.charAt(0).toLowerCase() + segment.slice(1) : segment))
    .join('.');
}
