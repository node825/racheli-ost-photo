import { useQuery, useSuspenseQuery } from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useLanguage } from '@/hooks/useLanguage';
import { siteSettingsService } from '@/services/site-settings.service';

// Hooks wrap services in TanStack Query. Pages read data with Suspense: a QueryBoundary above them shows
// the skeleton while loading and the error state with "try again" when a request fails.
export function useSiteSettings() {
  const language = useLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.siteSettings(language),
    queryFn: ({ signal }) => siteSettingsService.get(language, signal),
    staleTime: 5 * 60_000,
  });
}

/**
 * Non-suspending variant for the shell (footer links, WhatsApp buttons): the layout renders at once and
 * fills in contact details when they arrive. Returns undefined until then.
 */
export function useOptionalSiteSettings() {
  const language = useLanguage();

  const { data } = useQuery({
    queryKey: queryKeys.siteSettings(language),
    queryFn: ({ signal }) => siteSettingsService.get(language, signal),
    staleTime: 5 * 60_000,
  });

  return data;
}
