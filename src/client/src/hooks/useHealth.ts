import { useQuery } from '@tanstack/react-query';

import { queryKeys } from '@/api/query-keys';
import { healthService, type HealthReport } from '@/services/health.service';

/**
 * The API health report for the system status line in the admin shell, refreshed every minute. A plain
 * query with no retry: a failing report is itself the information, shown as "problem" at once.
 */
export function useHealth() {
  return useQuery({
    queryKey: queryKeys.health,
    queryFn: ({ signal }) => healthService.report(signal),
    staleTime: 30_000,
    refetchInterval: 60_000,
    retry: false,
  });
}

export type CheckVerdict = 'ok' | 'problem' | 'loading';

/**
 * Reads one named check out of the health query. While the API itself is down the 503 arrives without its
 * body, so a failed request counts as a problem with every check. Shared by the sidebar and the dashboard.
 */
export function healthVerdict(
  health: { data: HealthReport | undefined; isPending: boolean; isError: boolean },
  checkName: string,
): CheckVerdict {
  if (health.isPending) {
    return 'loading';
  }

  if (health.isError || !health.data) {
    return 'problem';
  }

  const check = health.data.checks.find((entry) => entry.name === checkName);
  return check?.status === 'Healthy' ? 'ok' : 'problem';
}
