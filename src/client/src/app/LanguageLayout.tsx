import { useEffect } from 'react';
import { Navigate, useParams } from 'react-router';

import { PublicLayout } from '@/app/layouts/PublicLayout';
import { applyLanguage, DEFAULT_LANGUAGE, isLanguage } from '@/i18n';

/**
 * The `/:lang` segment owns the display language: it switches i18next and sets `lang` and `dir` on <html>.
 * An unknown segment redirects to Hebrew.
 */
export function LanguageLayout() {
  const { lang } = useParams<{ lang?: string }>();
  const language = isLanguage(lang) ? lang : null;

  useEffect(() => {
    if (language) {
      void applyLanguage(language);
    }
  }, [language]);

  if (!language) {
    return <Navigate to={`/${DEFAULT_LANGUAGE}`} replace />;
  }

  return <PublicLayout key={language} />;
}
