import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';

import { QueryBoundary } from '@/components/common/QueryBoundary';
import { Skeleton } from '@/components/ui/skeleton';
import { useAdminCategories } from '@/hooks/useAdminCategories';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { useDashboardSummary } from '@/hooks/useDashboard';
import { cn } from '@/lib/cn';
import { localeOf } from '@/lib/format';

// Where the two "work waiting" cards lead. The query parameters are the convention the Bookings and
// Photos screens read for their status filters.
export const NEW_REQUESTS_PATH = '/admin/bookings?status=New';
export const UNPUBLISHED_PHOTOS_PATH = '/admin/photos?status=Unpublished';

/**
 * The four stat cards of the reference: two pastel gradient cards that link to the work waiting (one
 * asymmetric 60 px corner each, mirrored), then two ground cards with totals. Only the two gradient
 * cards are links; the totals have no screen of their own.
 */
export function StatCards() {
  const { t } = useTranslation();
  const { data: summary } = useDashboardSummary();

  return (
    <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
      <StatCard
        to={NEW_REQUESTS_PATH}
        value={summary.newRequests}
        label={t('admin.dashboard.stats.newRequests')}
        hint={t('admin.dashboard.stats.newRequestsHint')}
        className="rounded-ee-[60px] bg-linear-150 from-butter to-peach"
      />
      <StatCard
        to={UNPUBLISHED_PHOTOS_PATH}
        value={summary.unpublishedPhotos}
        label={t('admin.dashboard.stats.unpublishedPhotos')}
        hint={t('admin.dashboard.stats.unpublishedPhotosHint')}
        className="rounded-se-[60px] bg-linear-150 from-lilac to-sky"
      />
      <StatCard
        value={summary.publishedPhotos}
        label={t('admin.dashboard.stats.publishedPhotos')}
        hint={
          <QueryBoundary fallback={<Skeleton className="h-4 w-28" />} errorFallback={() => null}>
            <CategoryCountHint />
          </QueryBoundary>
        }
        className="bg-ground"
      />
      <StatCard
        value={summary.requestsThisMonth}
        label={t('admin.dashboard.stats.requestsThisMonth')}
        hint={t('admin.dashboard.stats.requestsThisMonthHint')}
        className="bg-ground"
      />
    </div>
  );
}

/**
 * "In N categories", counted from the active categories. It loads behind its own boundary so the card's
 * number never waits for a second request, and a failure here leaves the card without a hint.
 */
function CategoryCountHint() {
  const { t } = useTranslation();
  const { data: categories } = useAdminCategories();
  const count = categories.filter((category) => category.isActive).length;

  return <>{t('admin.dashboard.stats.publishedPhotosHint', { count })}</>;
}

interface StatCardProps {
  value: number;
  label: string;
  hint: ReactNode;
  /** When given, the whole card is the link. */
  to?: string;
  className?: string;
}

/** Fredoka 48 px number, 15 px semibold label, 13 px light hint, all in ink on the pastel. */
function StatCard({ value, label, hint, to, className }: StatCardProps) {
  const language = useCurrentLanguage();
  const cardClassName = cn(
    'flex min-h-[140px] flex-col gap-1.5 rounded-[22px] p-[22px] text-ink',
    className,
  );
  const content = (
    <>
      <div className="font-display text-[48px] leading-none font-medium">
        {new Intl.NumberFormat(localeOf(language)).format(value)}
      </div>
      <div className="text-[15px] font-semibold">{label}</div>
      <div className="text-[13px] font-light">{hint}</div>
    </>
  );

  if (to) {
    return (
      <Link to={to} className={cn(cardClassName, 'transition-opacity hover:opacity-90')}>
        {content}
      </Link>
    );
  }

  return <div className={cardClassName}>{content}</div>;
}
