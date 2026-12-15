import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router';

import { QueryBoundary } from '@/components/common/QueryBoundary';
import { Skeleton } from '@/components/ui/skeleton';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { usePageTitle } from '@/hooks/usePageTitle';
import { directionOf } from '@/i18n';

import { FaqTab } from './FaqTab';
import { SiteSettingsTab } from './SiteSettingsTab';
import { TestimonialsTab } from './TestimonialsTab';

const CONTENT_TABS = ['settings', 'testimonials', 'faq'] as const;

export type ContentTab = (typeof CONTENT_TABS)[number];

/** The query parameter that names the open tab, so other screens can link straight to one. */
export const CONTENT_TAB_PARAM = 'tab';

const DEFAULT_TAB: ContentTab = 'settings';

function isContentTab(value: string | null): value is ContentTab {
  return value !== null && (CONTENT_TABS as readonly string[]).includes(value);
}

/**
 * Screen 13 (docs/design/screens/13-admin-content.html): three tabs over the site's editable content. The
 * open tab lives in `?tab=`, so the dashboard can deep link to `?tab=testimonials` and a refresh keeps it.
 */
export function ContentPage() {
  const { t } = useTranslation();
  const language = useCurrentLanguage();
  usePageTitle(t('admin.content.pageTitle'));

  const [searchParams, setSearchParams] = useSearchParams();
  const requested = searchParams.get(CONTENT_TAB_PARAM);
  const tab: ContentTab = isContentTab(requested) ? requested : DEFAULT_TAB;

  function selectTab(value: string) {
    if (!isContentTab(value)) {
      return;
    }

    setSearchParams(
      (previous) => {
        const next = new URLSearchParams(previous);
        next.set(CONTENT_TAB_PARAM, value);
        return next;
      },
      { replace: true },
    );
  }

  return (
    <>
      <header>
        <h1 className="m-0 font-display text-[44px] leading-[1.05] font-medium text-balance">
          {t('admin.content.title')}
        </h1>
      </header>

      <Tabs value={tab} onValueChange={selectTab} dir={directionOf(language)}>
        <TabsList aria-label={t('admin.content.title')}>
          {CONTENT_TABS.map((value) => (
            <TabsTrigger key={value} value={value} className="min-h-11">
              {t(`admin.content.tabs.${value}`)}
            </TabsTrigger>
          ))}
        </TabsList>

        <TabsContent value="settings">
          <QueryBoundary fallback={<FormSkeleton />}>
            <SiteSettingsTab />
          </QueryBoundary>
        </TabsContent>
        <TabsContent value="testimonials">
          <QueryBoundary fallback={<ListSkeleton />}>
            <TestimonialsTab />
          </QueryBoundary>
        </TabsContent>
        <TabsContent value="faq">
          <QueryBoundary fallback={<ListSkeleton />}>
            <FaqTab />
          </QueryBoundary>
        </TabsContent>
      </Tabs>
    </>
  );
}

/** The shape of the settings form while it loads. */
function FormSkeleton() {
  return (
    <div
      aria-busy="true"
      className="flex max-w-[960px] flex-col gap-4 rounded-[22px] rounded-ee-[70px] border border-line p-6"
    >
      <Skeleton className="h-8 w-48" />
      <div className="grid gap-4 sm:grid-cols-2">
        <Skeleton className="h-[46px]" />
        <Skeleton className="h-[46px]" />
        <Skeleton className="h-[46px] sm:col-span-2" />
      </div>
      <Skeleton className="h-28" />
    </div>
  );
}

/** The shape of a list tab while it loads: a heading row and three rows. */
function ListSkeleton() {
  return (
    <div aria-busy="true" className="flex flex-col gap-4">
      <div className="flex items-center justify-between">
        <Skeleton className="h-8 w-48" />
        <Skeleton className="h-11 w-36 rounded-full" />
      </div>
      <Skeleton className="h-14" />
      <Skeleton className="h-14" />
      <Skeleton className="h-14" />
    </div>
  );
}
