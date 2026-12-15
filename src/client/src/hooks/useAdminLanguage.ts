import { useCallback } from 'react';

import { otherLanguage, type Language } from '@/i18n';
import { useUiStore } from '@/stores/ui.store';

/**
 * The admin display language preference: read by AdminRoot, which applies it to i18next and
 * to <html>, and flipped by the switch in the sidebar footer. Persisted by the store.
 */
export function useAdminLanguage(): {
  language: Language;
  setLanguage: (language: Language) => void;
  toggle: () => void;
} {
  const language = useUiStore((state) => state.adminLanguage);
  const setLanguage = useUiStore((state) => state.setAdminLanguage);
  const toggle = useCallback(() => setLanguage(otherLanguage(language)), [language, setLanguage]);

  return { language, setLanguage, toggle };
}
