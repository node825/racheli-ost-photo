import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';

import { BookingStatusChip } from '@/components/common/BookingStatusChip';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import { TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { cn } from '@/lib/cn';
import { formatDate, formatDateTime } from '@/lib/format';
import type { PagedBookingRequests } from '@/types/api';

interface BookingsTableProps {
  data: PagedBookingRequests;
  selectedId: string | null;
  /** True while the rows on screen belong to the previous page or filter and the next one is loading. */
  isStale: boolean;
  /** The `search` of the link that opens a request in the detail panel. */
  detailHref: (id: string) => string;
  onPageChange: (page: number) => void;
}

/**
 * The paged table of the reference: reference code, parent, package, preferred date, received, status.
 * The parent's name is the link that opens the detail panel, so every row is reachable by keyboard and
 * the open request has a URL. The footer pages with two buttons and "page X of Y".
 */
export function BookingsTable({
  data,
  selectedId,
  isStale,
  detailHref,
  onPageChange,
}: BookingsTableProps) {
  const { t } = useTranslation();
  const language = useCurrentLanguage();

  const totalPages = data.totalPages ?? Math.max(1, Math.ceil(data.totalCount / data.pageSize));
  const hasPrevious = data.page > 1;
  const hasNext = data.hasMore ?? data.page < totalPages;

  return (
    <section
      aria-busy={isStale || undefined}
      className={cn(
        'flex flex-col overflow-hidden rounded-[22px] border border-line bg-surface transition-opacity',
        isStale && 'opacity-60',
      )}
    >
      <div className="overflow-x-auto">
        <table className="w-full border-collapse text-start text-[15px]">
          <caption className="sr-only">{t('admin.bookings.table.caption')}</caption>
          <TableHeader>
            <TableRow className="bg-ground hover:bg-ground">
              <TableHead className="ps-6">{t('admin.bookings.table.reference')}</TableHead>
              <TableHead>{t('admin.bookings.table.name')}</TableHead>
              <TableHead>{t('admin.bookings.table.package')}</TableHead>
              <TableHead>{t('admin.bookings.table.preferredDate')}</TableHead>
              <TableHead>{t('admin.bookings.table.created')}</TableHead>
              <TableHead className="pe-6">{t('admin.bookings.table.status')}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {data.items.map((row) => {
              const selected = row.id === selectedId;

              return (
                <TableRow key={row.id} className={cn(selected && 'bg-ground')}>
                  <TableCell className="ps-6 font-label text-[13px] tracking-[0.04em] text-ink-muted">
                    {row.referenceCode}
                  </TableCell>
                  <TableCell className="py-0 font-semibold">
                    <Link
                      to={{ search: detailHref(row.id) }}
                      aria-current={selected ? 'true' : undefined}
                      className="flex min-h-[44px] items-center transition-colors hover:text-accent"
                    >
                      {row.fullName}
                    </Link>
                  </TableCell>
                  <TableCell>{row.packageName ?? t('admin.bookings.detail.packageNone')}</TableCell>
                  <TableCell>
                    {row.preferredDate
                      ? formatDate(row.preferredDate, language)
                      : t('admin.bookings.detail.dateFlexible')}
                  </TableCell>
                  <TableCell className="text-ink-muted">
                    {formatDateTime(row.createdAt, language)}
                  </TableCell>
                  <TableCell className="pe-6">
                    <BookingStatusChip status={row.status} />
                  </TableCell>
                </TableRow>
              );
            })}
          </TableBody>
        </table>
      </div>

      <footer className="flex flex-wrap items-center justify-between gap-3 border-t border-line px-6 py-3 text-sm text-ink-muted">
        <span>{t('admin.bookings.pagination.total', { total: data.totalCount })}</span>
        <div className="flex flex-wrap items-center gap-3">
          <Button
            variant="outline"
            size="sm"
            className="text-sm"
            disabled={!hasPrevious}
            onClick={() => onPageChange(data.page - 1)}
          >
            {t('admin.bookings.pagination.previous')}
          </Button>
          <span aria-live="polite">
            {t('admin.bookings.pagination.page', { page: data.page, total: totalPages })}
          </span>
          <Button
            variant="outline"
            size="sm"
            className="text-sm"
            disabled={!hasNext}
            onClick={() => onPageChange(data.page + 1)}
          >
            {t('admin.bookings.pagination.next')}
          </Button>
        </div>
      </footer>
    </section>
  );
}

/** The shape of the table while the first page loads. */
export function BookingsTableSkeleton() {
  return (
    <div
      aria-busy="true"
      className="flex flex-col gap-3 rounded-[22px] border border-line bg-surface p-6"
    >
      <Skeleton className="h-9 w-full rounded-[12px]" />
      {Array.from({ length: 6 }, (_, index) => (
        <Skeleton key={index} className="h-11 w-full rounded-[12px]" />
      ))}
    </div>
  );
}
