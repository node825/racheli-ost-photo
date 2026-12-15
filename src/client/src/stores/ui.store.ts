import { create } from 'zustand';

import { DEFAULT_LANGUAGE, isLanguage, type Language } from '@/i18n';

/** Where the admin display language is remembered between visits. */
export const ADMIN_LANGUAGE_STORAGE_KEY = 'rop.admin-language';

interface UiState {
  mobileMenuOpen: boolean;
  openMobileMenu: () => void;
  closeMobileMenu: () => void;
  toggleMobileMenu: () => void;
  /**
   * The language the admin area is shown in. Admin routes carry no language segment, so this is a saved
   * preference, Hebrew by default. It lives here and not in the auth store so signing out keeps it.
   */
  adminLanguage: Language;
  setAdminLanguage: (language: Language) => void;
}

/** Small cross-component UI state. Server data lives in TanStack Query, never here. */
export const useUiStore = create<UiState>((set) => ({
  mobileMenuOpen: false,
  openMobileMenu: () => set({ mobileMenuOpen: true }),
  closeMobileMenu: () => set({ mobileMenuOpen: false }),
  toggleMobileMenu: () => set((state) => ({ mobileMenuOpen: !state.mobileMenuOpen })),
  adminLanguage: readAdminLanguage(),
  setAdminLanguage: (language) => {
    writeAdminLanguage(language);
    set({ adminLanguage: language });
  },
}));

// Storage can be missing or blocked (private mode, quota, embedded frames); the app must still start.
function readAdminLanguage(): Language {
  try {
    const stored = globalThis.localStorage.getItem(ADMIN_LANGUAGE_STORAGE_KEY) ?? undefined;
    return isLanguage(stored) ? stored : DEFAULT_LANGUAGE;
  } catch {
    return DEFAULT_LANGUAGE;
  }
}

function writeAdminLanguage(language: Language): void {
  try {
    globalThis.localStorage.setItem(ADMIN_LANGUAGE_STORAGE_KEY, language);
  } catch {
    // The preference lives in memory until the page closes.
  }
}
