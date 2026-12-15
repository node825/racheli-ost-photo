import { useTranslation } from 'react-i18next';

import { DEFAULT_LANGUAGE, isLanguage, type Language } from '@/i18n';

/**
 * The language i18next is showing right now: the URL segment on the public site, the saved preference in
 * the admin. Re-renders when the language changes, so query keys built from it follow along.
 */
export function useCurrentLanguage(): Language {
  const { i18n } = useTranslation();
  return isLanguage(i18n.language) ? i18n.language : DEFAULT_LANGUAGE;
}
