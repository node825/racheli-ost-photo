import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';

import { DancingHeading } from '@/components/common/DancingHeading';
import { Eyebrow } from '@/components/common/Eyebrow';
import { QueryBoundary } from '@/components/common/QueryBoundary';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { usePageTitle } from '@/hooks/usePageTitle';
import { todayIsoDate } from '@/lib/format';

import { formatEyebrowDate, greetingPeriodOf } from './dashboard-time';
import { LatestRequests } from './LatestRequests';
import { PHOTOS_PATH, QuickActions } from './QuickActions';
import { StatCards } from './StatCards';
import { SystemStatusCard } from './SystemStatusCard';

/**
 * Screen 9 (docs/design/screens/09-admin-dashboard.html): the greeting with today's date, four stat
 * cards, the five latest booking requests, quick actions and the system status. The header needs no
 * data, so each data section loads behind its own boundary and the shell never collapses into one
 * skeleton. The sections share the dashboard query, so the page costs a single request plus the
 * category list for the "in N categories" hint and the health report.
 */
export function DashboardPage() {
  const { t } = useTranslation();
  usePageTitle(t('admin.dashboard.pageTitle'));

  return (
    <>
      <DashboardHeader />

      <QueryBoundary fallback={<StatCardsSkeleton />}>
        <StatCards />
      </QueryBoundary>

      <div className="grid items-start gap-5 lg:grid-cols-[1.6fr_1fr]">
        <QueryBoundary fallback={<Skeleton className="h-80 rounded-[22px]" />}>
          <LatestRequests />
        </QueryBoundary>
        <div className="flex flex-col gap-5">
          <QueryBoundary fallback={<Skeleton className="h-56 rounded-[22px]" />}>
            <QuickActions />
          </QueryBoundary>
          <SystemStatusCard />
        </div>
      </div>
    </>
  );
}

/**
 * The date eyebrow, the time-of-day greeting with one dancing letter from the locale markup, and the
 * accent pill to the photo upload. The greeting is Racheli's by name: the admin area has one user.
 */
function DashboardHeader() {
  const { t } = useTranslation();
  const language = useCurrentLanguage();
  const now = new Date();

  return (
    <header className="flex flex-wrap items-end justify-between gap-3">
      <div className="flex flex-col gap-1">
        <Eyebrow className="text-[13px] text-ink-muted">
          <time dateTime={todayIsoDate()}>{formatEyebrowDate(now, language)}</time>
        </Eyebrow>
        <DancingHeading
          text={t(`admin.dashboard.greeting.${greetingPeriodOf(now)}`)}
          className="font-display text-[44px] leading-[1.05] font-medium text-balance"
        />
      </div>
      <Button asChild variant="primary" size="sm">
        <Link to={PHOTOS_PATH}>{t('admin.dashboard.uploadPhotos')}</Link>
      </Button>
    </header>
  );
}

/** The shape of the four cards while the summary loads. */
function StatCardsSkeleton() {
  return (
    <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4" aria-busy="true">
      {Array.from({ length: 4 }, (_, index) => (
        <Skeleton key={index} className="h-[140px] rounded-[22px]" />
      ))}
    </div>
  );
}
