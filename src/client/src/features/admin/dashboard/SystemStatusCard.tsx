import { useTranslation } from 'react-i18next';

import { healthVerdict, useHealth } from '@/hooks/useHealth';
import { cn } from '@/lib/cn';
import { HEALTH_CHECKS } from '@/services/health.service';

import { DashboardCard } from './DashboardCard';

/**
 * Database and media folder from `/health`, read the same way as the sidebar's status line: a plain
 * query, so the card renders at once and says "checking" until the report arrives. The reference also
 * shows "errors in the last 24 hours"; no endpoint reports that, so the row is left out.
 */
// TODO(v1.1): add the "errors in 24 hours" row once the API exposes an error count.
export function SystemStatusCard() {
  const { t } = useTranslation();
  const health = useHealth();

  const rows = [
    {
      key: HEALTH_CHECKS.database,
      label: t('admin.status.database'),
      verdict: healthVerdict(health, HEALTH_CHECKS.database),
    },
    {
      key: HEALTH_CHECKS.media,
      label: t('admin.status.media'),
      verdict: healthVerdict(health, HEALTH_CHECKS.media),
    },
  ];

  return (
    <DashboardCard title={t('admin.status.title')}>
      <dl className="m-0 flex flex-col gap-2.5 text-[15px]">
        {rows.map((row) => (
          <div key={row.key} className="flex items-center justify-between gap-3">
            <dt className="font-light">{row.label}</dt>
            <dd className="m-0 flex items-center gap-2 font-semibold">
              <span
                aria-hidden="true"
                className={cn(
                  'size-2.5 shrink-0 rounded-full',
                  row.verdict === 'ok' && 'bg-sage',
                  row.verdict === 'problem' && 'bg-accent',
                  row.verdict === 'loading' && 'bg-line-strong',
                )}
              />
              <span className={cn(row.verdict === 'loading' && 'text-ink-muted')}>
                {t(`admin.status.${row.verdict}`)}
              </span>
            </dd>
          </div>
        ))}
      </dl>
    </DashboardCard>
  );
}
