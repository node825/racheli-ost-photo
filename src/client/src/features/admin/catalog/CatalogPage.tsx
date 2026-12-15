import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router';

import { QueryBoundary } from '@/components/common/QueryBoundary';
import { Skeleton } from '@/components/ui/skeleton';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { usePageTitle } from '@/hooks/usePageTitle';

import { CategoriesTab } from './CategoriesTab';
import { PackagesTab } from './PackagesTab';

export type CatalogTab = 'categories' | 'packages';

/** The query parameter that names the open tab, so the dashboard can deep link to `?tab=packages`. */
export const CATALOG_TAB_PARAM = 'tab';

function parseTab(value: string | null): CatalogTab {
  return value === 'packages' ? 'packages' : 'categories';
}

/**
 * Screen 11 (docs/design/screens/11-admin-catalog.html): the title and two tabs. Categories is a table
 * with a side form, Packages is a card grid with a side form. The open tab lives in the URL, and only the
 * open tab loads its data.
 */
export function CatalogPage() {
  const { t } = useTranslation();
  const [searchParams, setSearchParams] = useSearchParams();
  const tab = parseTab(searchParams.get(CATALOG_TAB_PARAM));
  usePageTitle(t('admin.catalog.pageTitle'));

  function openTab(value: string) {
    setSearchParams(
      (previous) => {
        const next = new URLSearchParams(previous);
        next.set(CATALOG_TAB_PARAM, parseTab(value));
        return next;
      },
      { replace: true },
    );
  }

  return (
    <>
      <header>
        <h1 className="m-0 font-display text-[44px] leading-[1.05] font-medium text-balance">
          {t('admin.catalog.title')}
        </h1>
      </header>

      <Tabs value={tab} onValueChange={openTab}>
        <TabsList aria-label={t('admin.catalog.tabsLabel')}>
          <TabsTrigger value="categories" className="min-h-11">
            {t('admin.catalog.tabs.categories')}
          </TabsTrigger>
          <TabsTrigger value="packages" className="min-h-11">
            {t('admin.catalog.tabs.packages')}
          </TabsTrigger>
        </TabsList>

        <TabsContent value="categories">
          <QueryBoundary fallback={<TableSkeleton />}>
            <CategoriesTab />
          </QueryBoundary>
        </TabsContent>
        <TabsContent value="packages">
          <QueryBoundary fallback={<CardsSkeleton />}>
            <PackagesTab />
          </QueryBoundary>
        </TabsContent>
      </Tabs>
    </>
  );
}

/** The shape of the categories tab while it loads: a table and the side panel. */
function TableSkeleton() {
  return (
    <div className="grid items-start gap-[22px] lg:grid-cols-[1.5fr_1fr]" aria-busy="true">
      <Skeleton className="h-80 w-full rounded-[22px]" />
      <Skeleton className="h-64 w-full rounded-[22px] rounded-ee-[70px]" />
    </div>
  );
}

/** The shape of the packages tab while it loads: three cards and the side panel. */
function CardsSkeleton() {
  return (
    <div className="grid items-start gap-[22px] lg:grid-cols-[1.5fr_1fr]" aria-busy="true">
      <div className="grid gap-4 sm:grid-cols-2">
        {Array.from({ length: 3 }, (_, index) => (
          <Skeleton key={index} className="h-44 rounded-[22px]" />
        ))}
      </div>
      <Skeleton className="h-64 w-full rounded-[22px] rounded-ee-[70px]" />
    </div>
  );
}
