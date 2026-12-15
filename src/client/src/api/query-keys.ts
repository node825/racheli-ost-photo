import type { Language } from '@/i18n';
import type { BookingStatus, PhotoStatusFilter } from '@/types/api';

/**
 * Every TanStack Query key in one place, so mutations invalidate exactly what they change.
 * Responses are localised, so the language is part of each key. The language-free roots (`root`, `all`)
 * are what mutations invalidate: one call drops both languages of an aggregate.
 */

/** Filters of the admin photo grid. Paging is not part of the key: the grid loads one page of up to 100. */
export interface AdminPhotoFilters {
  categorySlug: string | null;
  status: PhotoStatusFilter;
}

/** Filters of the admin booking table. The page is part of the key because the table is paged. */
export interface AdminBookingFilters {
  status: BookingStatus | null;
  page: number;
}

/**
 * A per-language key function with its language-free `root` attached: `queryKeys.packages(language)`
 * reads one language, `queryKeys.packages.root` invalidates both.
 */
function withRoot<const TRoot extends readonly string[]>(root: TRoot) {
  return Object.assign((language: Language) => [...root, language] as const, { root });
}

export const queryKeys = {
  siteSettings: withRoot(['site-settings']),
  categories: {
    root: ['categories'] as const,
    all: (language: Language) => ['categories', language] as const,
    bySlug: (slug: string, language: Language) =>
      ['categories', 'by-slug', slug, language] as const,
  },
  photos: {
    /** Prefix of every public photo query: lists, featured and by id. */
    all: ['photos'] as const,
    list: (categorySlug: string | null, language: Language) =>
      ['photos', 'list', categorySlug ?? 'all', language] as const,
    featured: (language: Language) => ['photos', 'featured', language] as const,
    byId: (id: string, language: Language) => ['photos', 'by-id', id, language] as const,
  },
  packages: withRoot(['packages']),
  testimonials: withRoot(['testimonials']),
  faq: withRoot(['faq']),
  auth: {
    /** Prefix of every auth query, so logout can drop them in one call. */
    all: ['auth'] as const,
    /** The signed-in admin. Not localised, so no language in the key. */
    me: () => ['auth', 'me'] as const,
  },
  /** The API health report shown in the admin shell. Not localised. */
  health: ['health'] as const,
  admin: {
    /** Prefix of every admin query (all start with 'admin'), so logout can drop them in one call. */
    all: ['admin'] as const,
    /** The dashboard summary; the sidebar badge and the Dashboard page share it, mutations invalidate `.root`. */
    dashboard: withRoot(['admin', 'dashboard']),
    photos: {
      all: ['admin', 'photos'] as const,
      list: (filters: AdminPhotoFilters, language: Language) =>
        [
          'admin',
          'photos',
          'list',
          filters.categorySlug ?? 'all',
          filters.status,
          language,
        ] as const,
    },
    categories: withRoot(['admin', 'categories']),
    packages: withRoot(['admin', 'packages']),
    bookings: {
      all: ['admin', 'bookings'] as const,
      list: (filters: AdminBookingFilters, language: Language) =>
        ['admin', 'bookings', 'list', filters.status ?? 'all', filters.page, language] as const,
      byId: (id: string, language: Language) =>
        ['admin', 'bookings', 'by-id', id, language] as const,
    },
    testimonials: withRoot(['admin', 'testimonials']),
    faq: withRoot(['admin', 'faq']),
    siteSettings: withRoot(['admin', 'site-settings']),
  },
};
