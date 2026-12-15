import { useParams } from 'react-router';

import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { isLanguage, type Language } from '@/i18n';

/**
 * The display language, taken from the first URL segment (`/he/...`, `/en/...`). Routes without that
 * segment (the admin) get the language i18next is showing, which the admin shell applies.
 */
export function useLanguage(): Language {
  const { lang } = useParams<{ lang?: string }>();
  const current = useCurrentLanguage();
  return isLanguage(lang) ? lang : current;
}

/** Builds a path inside the current language, e.g. `localized('gallery')` gives `/he/gallery`. */
export function useLocalizedPath(): (path?: string) => string {
  const language = useLanguage();
  return (path = '') => `/${language}${path ? `/${path.replace(/^\/+/, '')}` : ''}`;
}
