import { useTranslation } from 'react-i18next';
import { Outlet } from 'react-router';

import { AdminSidebar } from '@/app/layouts/AdminSidebar';
import { OfflineBanner } from '@/components/common/OfflineBanner';
import { QueryBoundary } from '@/components/common/QueryBoundary';
import { Skeleton } from '@/components/ui/skeleton';

/**
 * The admin shell behind RequireAuth (docs/design/screens/09-admin-dashboard.html): a 240 px sidebar in
 * ink at the start side (right in Hebrew) and the page on white, with denser spacing than the public site.
 * Under 1024 px the sidebar stacks above the page.
 */
export function AdminLayout() {
  const { t } = useTranslation();

  return (
    <div className="flex min-h-dvh flex-col bg-surface text-ink">
      <a
        href="#main"
        className="sr-only z-50 rounded-full bg-ink px-5 py-3 text-ground focus:not-sr-only focus:fixed focus:start-4 focus:top-4"
      >
        {t('nav.skipToContent')}
      </a>
      <OfflineBanner />
      <div className="flex flex-1 flex-wrap">
        <AdminSidebar />
        <main
          id="main"
          className="flex min-w-0 flex-1 basis-full flex-col gap-7 px-5 py-6 sm:px-8 lg:basis-0 lg:px-10 lg:py-9"
        >
          <QueryBoundary fallback={<PageSkeleton />}>
            <Outlet />
          </QueryBoundary>
        </main>
      </div>
    </div>
  );
}

/** Shown while a page's data loads: the shape of a header and a table. */
function PageSkeleton() {
  return (
    <div className="flex flex-col gap-7" aria-busy="true">
      <Skeleton className="h-12 w-72 max-w-full" />
      <Skeleton className="h-64 w-full rounded-[22px] rounded-ee-[60px]" />
    </div>
  );
}
