import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';

import { useDashboardSummary } from '@/hooks/useDashboard';

import { DashboardCard } from './DashboardCard';
import { UNPUBLISHED_PHOTOS_PATH } from './StatCards';

// The `tab` query parameters are the convention the Content and Catalog screens read to open a tab.
export const PHOTOS_PATH = '/admin/photos';
export const ADD_TESTIMONIAL_PATH = '/admin/content?tab=testimonials';
export const UPDATE_PRICES_PATH = '/admin/catalog?tab=packages';

/**
 * Three shortcuts to the jobs the admin does most. The first one carries the number of unpublished
 * photos; with nothing waiting it still opens the photo grid, unfiltered, and says so.
 */
export function QuickActions() {
  const { t } = useTranslation();
  const { data: summary } = useDashboardSummary();
  const waiting = summary.unpublishedPhotos;

  const actions = [
    waiting > 0
      ? {
          to: UNPUBLISHED_PHOTOS_PATH,
          label: t('admin.dashboard.quickActions.approvePhotos', { count: waiting }),
        }
      : { to: PHOTOS_PATH, label: t('admin.dashboard.quickActions.approvePhotosNone') },
    { to: ADD_TESTIMONIAL_PATH, label: t('admin.dashboard.quickActions.addTestimonial') },
    { to: UPDATE_PRICES_PATH, label: t('admin.dashboard.quickActions.updatePrices') },
  ];

  return (
    <DashboardCard title={t('admin.dashboard.quickActions.title')}>
      <ul className="m-0 flex list-none flex-col gap-3 p-0">
        {actions.map((action) => (
          <li key={action.to}>
            <Link
              to={action.to}
              className="flex min-h-[44px] items-center rounded-[14px] bg-ground px-3.5 py-3 text-[15px] font-semibold transition-colors hover:bg-line"
            >
              {action.label}
            </Link>
          </li>
        ))}
      </ul>
    </DashboardCard>
  );
}
