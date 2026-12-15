import i18next from 'i18next';
import { initReactI18next } from 'react-i18next';

import en from './locales/en.json';
import he from './locales/he.json';

export const SUPPORTED_LANGUAGES = ['he', 'en'] as const;
export type Language = (typeof SUPPORTED_LANGUAGES)[number];
export const DEFAULT_LANGUAGE: Language = 'he';

export function isLanguage(value: string | undefined): value is Language {
  return value === 'he' || value === 'en';
}

export function directionOf(language: Language): 'rtl' | 'ltr' {
  return language === 'he' ? 'rtl' : 'ltr';
}

export function otherLanguage(language: Language): Language {
  return language === 'he' ? 'en' : 'he';
}

// All display strings live in the two locale files; the URL's first segment picks the language.
void i18next.use(initReactI18next).init({
  resources: {
    he: { translation: he },
    en: { translation: en },
  },
  lng: DEFAULT_LANGUAGE,
  fallbackLng: DEFAULT_LANGUAGE,
  supportedLngs: [...SUPPORTED_LANGUAGES],
  interpolation: { escapeValue: false },
  returnNull: false,
});

/** Applies the language to i18next and to the document (lang and dir). */
export async function applyLanguage(language: Language): Promise<void> {
  if (i18next.language !== language) {
    await i18next.changeLanguage(language);
  }

  document.documentElement.lang = language;
  document.documentElement.dir = directionOf(language);
}

export default i18next;
