import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router';

import { EmptyState } from '@/components/common/EmptyState';
import { ErrorState } from '@/components/common/ErrorState';
import { QueryBoundary } from '@/components/common/QueryBoundary';
import { useAdminBookings } from '@/hooks/useAdminBookings';
import { usePageTitle } from '@/hooks/usePageTitle';

import {
  BookingDetailPanel,
  BookingDetailPlaceholder,
  BookingDetailSkeleton,
} from './BookingDetailPanel';
import { BookingFilters } from './BookingFilters';
import {
  bookingSearchString,
  readBookingSearch,
  writeBookingSearch,
  type BookingSearch,
} from './bookingSearch';
import { BookingsTable, BookingsTableSkeleton } from './BookingsTable';

/**
 * Screen 12 (docs/design/screens/12-admin-bookings.html): status chips, the paged table and the detail
 * panel of the chosen request, side by side on desktop and stacked on phones. Filter, page and open
 * request live in the URL (`?status=`, `?page=`, `?id=`), so the dashboard can link to the new requests
 * and a request can be shared or reloaded.
 */
export function BookingsPage() {
  const { t } = useTranslation();
  usePageTitle(t('admin.bookings.pageTitle'));

  const [searchParams, setSearchParams] = useSearchParams();
  const search = readBookingSearch(searchParams);
  const list = useAdminBookings({ status: search.status, page: search.page });

  const hrefFor = (patch: Partial<BookingSearch>) => bookingSearchString({ ...search, ...patch });
  const update = (patch: Partial<BookingSearch>) =>
    setSearchParams(writeBookingSearch({ ...search, ...patch }));

  return (
    <>
      <header className="flex flex-wrap items-end justify-between gap-3">
        <h1 className="m-0 font-display text-[44px] leading-[1.05] font-medium text-balance">
          {t('admin.bookings.title')}
        </h1>
        <BookingFilters
          active={search.status}
          totalCount={list.data && !list.isPlaceholderData ? list.data.totalCount : null}
          hrefFor={(status) => hrefFor({ status, page: 1 })}
        />
      </header>

      <div className="grid gap-6 lg:grid-cols-[1.4fr_1fr] lg:items-start">
        <BookingsList
          list={list}
          search={search}
          detailHref={(id) => hrefFor({ id })}
          onPageChange={(page) => update({ page })}
        />

        <aside aria-label={t('admin.bookings.detail.title')} className="min-w-0">
          {search.id ? (
            // Keyed by the id: a request that failed to load must not keep the next one behind its error.
            <QueryBoundary key={search.id} fallback={<BookingDetailSkeleton />}>
              <BookingDetailPanel id={search.id} onClose={() => update({ id: null })} />
            </QueryBoundary>
          ) : (
            <BookingDetailPlaceholder />
          )}
        </aside>
      </div>
    </>
  );
}

interface BookingsListProps {
  list: ReturnType<typeof useAdminBookings>;
  search: BookingSearch;
  detailHref: (id: string) => string;
  onPageChange: (page: number) => void;
}

/** The table, or what stands in for it: skeletons on first load, the error card, the empty state. */
function BookingsList({ list, search, detailHref, onPageChange }: BookingsListProps) {
  const { t } = useTranslation();

  if (list.isPending) {
    return <BookingsTableSkeleton />;
  }

  if (list.isError) {
    return <ErrorState error={list.error} onRetry={() => void list.refetch()} />;
  }

  if (list.data.items.length === 0) {
    return (
      <EmptyState
        className="border border-line"
        text={search.status ? t('admin.bookings.emptyFiltered') : t('admin.bookings.empty')}
      />
    );
  }

  return (
    <BookingsTable
      data={list.data}
      selectedId={search.id}
      isStale={list.isPlaceholderData}
      detailHref={detailHref}
      onPageChange={onPageChange}
    />
  );
}
