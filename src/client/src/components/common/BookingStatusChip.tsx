import { useTranslation } from 'react-i18next';

import { cn } from '@/lib/cn';
import type { BookingStatus } from '@/types/api';

/** Every status in state-machine order; filter chips and selects list them this way. */
export const BOOKING_STATUSES: readonly BookingStatus[] = [
  'New',
  'Contacted',
  'Scheduled',
  'Completed',
  'Cancelled',
];

export function isBookingStatus(value: string): value is BookingStatus {
  return (BOOKING_STATUSES as readonly string[]).includes(value);
}

/**
 * Badge colours from docs/design/tokens.css (`--status-*`): pastels as backgrounds only, ink text on all
 * of them, and the muted line colour for a cancelled request.
 */
export const bookingStatusClassName: Record<BookingStatus, string> = {
  New: 'bg-butter text-ink',
  Contacted: 'bg-sky text-ink',
  Scheduled: 'bg-lilac text-ink',
  Completed: 'bg-sage text-ink',
  Cancelled: 'bg-line text-ink',
};

interface BookingStatusChipProps {
  status: BookingStatus;
  className?: string;
}

/** The status pill of the admin tables and panels (dashboard and booking requests), one label set for both. */
export function BookingStatusChip({ status, className }: BookingStatusChipProps) {
  const { t } = useTranslation();

  return (
    <span
      className={cn(
        'inline-flex items-center rounded-full px-3 py-1 text-[13px] font-semibold whitespace-nowrap',
        bookingStatusClassName[status],
        className,
      )}
    >
      {t(`admin.common.bookingStatus.${status}`)}
    </span>
  );
}
