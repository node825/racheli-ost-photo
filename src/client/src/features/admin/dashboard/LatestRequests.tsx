import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';

import { BookingStatusChip } from '@/components/common/BookingStatusChip';
import { EmptyState } from '@/components/common/EmptyState';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { useDashboardSummary } from '@/hooks/useDashboard';

import { formatShortDate } from './dashboard-time';

export const ALL_REQUESTS_PATH = '/admin/bookings';

/** The summary already carries the latest five; the slice guards the layout should the API ever send more. */
const MAX_ROWS = 5;

/**
 * The "latest requests" section: name, package, preferred date and status chip for up to five booking
 * requests, with the link to the full table. The heading row sits above the bordered table rather than
 * inside it, so the shared Table component keeps its own frame.
 */
export function LatestRequests() {
  const { t } = useTranslation();
  const language = useCurrentLanguage();
  const headingId = useId();
  const { data: summary } = useDashboardSummary();
  const rows = summary.latestRequests.slice(0, MAX_ROWS);
  const notProvided = t('admin.dashboard.latest.notProvided');

  return (
    <section aria-labelledby={headingId} className="flex min-w-0 flex-col gap-3">
      <div className="flex flex-wrap items-center justify-between gap-3 px-1">
        <h2 id={headingId} className="m-0 font-display text-[24px] leading-tight font-medium">
          {t('admin.dashboard.latest.title')}
        </h2>
        <Link
          to={ALL_REQUESTS_PATH}
          className="inline-flex min-h-[44px] items-center text-sm font-semibold text-accent hover:underline"
        >
          {t('admin.dashboard.latest.allRequests')}
        </Link>
      </div>

      {rows.length === 0 ? (
        <EmptyState text={t('admin.dashboard.latest.empty')} className="bg-ground" />
      ) : (
        <Table>
          <TableHeader>
            <TableRow className="bg-ground hover:bg-ground">
              <TableHead>{t('admin.dashboard.latest.name')}</TableHead>
              <TableHead>{t('admin.dashboard.latest.package')}</TableHead>
              <TableHead>{t('admin.dashboard.latest.preferredDate')}</TableHead>
              <TableHead>{t('admin.dashboard.latest.status')}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {rows.map((request) => (
              <TableRow key={request.id}>
                <TableCell className="font-semibold">{request.fullName}</TableCell>
                <TableCell>{request.packageName ?? notProvided}</TableCell>
                <TableCell>
                  {request.preferredDate
                    ? formatShortDate(request.preferredDate, language)
                    : notProvided}
                </TableCell>
                <TableCell>
                  <BookingStatusChip status={request.status} />
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      )}
    </section>
  );
}
