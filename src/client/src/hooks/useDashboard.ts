import { useQuery, useSuspenseQuery } from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { dashboardService } from '@/services/dashboard.service';

/** The dashboard summary for the Dashboard page, read with Suspense behind a QueryBoundary. */
export function useDashboardSummary() {
  const language = useCurrentLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.admin.dashboard(language),
    queryFn: ({ signal }) => dashboardService.summary(language, signal),
    staleTime: 30_000,
  });
}

/**
 * The "new requests" count for the sidebar badge. Same key and data as the page, but a plain query: the
 * shell renders at once and never suspends on it, and the count refreshes every minute while the admin
 * works. Zero until the first answer arrives or while the request fails.
 */
export function useDashboardBadge(): number {
  const language = useCurrentLanguage();

  const { data } = useQuery({
    queryKey: queryKeys.admin.dashboard(language),
    queryFn: ({ signal }) => dashboardService.summary(language, signal),
    staleTime: 30_000,
    refetchInterval: 60_000,
  });

  return data?.newRequests ?? 0;
}
