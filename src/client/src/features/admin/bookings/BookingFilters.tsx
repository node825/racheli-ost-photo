import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';

import { BOOKING_STATUSES, bookingStatusClassName } from '@/components/common/BookingStatusChip';
import { cn } from '@/lib/cn';
import type { BookingStatus } from '@/types/api';

interface BookingFiltersProps {
  active: BookingStatus | null;
  /** How many requests the list on screen matches, or null while a different list is still loading. */
  totalCount: number | null;
  /** The `search` of the link that applies a status (null for all). */
  hrefFor: (status: BookingStatus | null) => string;
}

/**
 * The status chips of the reference header: real links, so a filter is a URL. The active chip takes the
 * colour of its status (ink for "all") and carries the count of the list it shows; the API has no
 * per-status counts, so the other chips stay plain.
 */
export function BookingFilters({ active, totalCount, hrefFor }: BookingFiltersProps) {
  const { t } = useTranslation();

  const chips: Array<{ status: BookingStatus | null; label: string }> = [
    { status: null, label: t('admin.bookings.filters.all') },
    ...BOOKING_STATUSES.map((status) => ({
      status,
      label: t(`admin.common.bookingStatus.${status}`),
    })),
  ];

  return (
    <nav aria-label={t('admin.bookings.filters.label')} className="flex flex-wrap gap-2">
      {chips.map((chip) => {
        const isActive = chip.status === active;
        const label =
          isActive && totalCount !== null
            ? t('admin.bookings.filters.withCount', { label: chip.label, total: totalCount })
            : chip.label;

        return (
          <Link
            key={chip.status ?? 'all'}
            to={{ search: hrefFor(chip.status) }}
            aria-current={isActive ? 'page' : undefined}
            className={cn(
              'inline-flex min-h-[44px] items-center justify-center rounded-full border px-[18px] text-sm font-semibold whitespace-nowrap transition-colors',
              isActive
                ? cn(
                    'border-transparent',
                    chip.status ? bookingStatusClassName[chip.status] : 'bg-ink text-ground',
                  )
                : 'border-line bg-surface text-ink hover:bg-ground',
            )}
          >
            {label}
          </Link>
        );
      })}
    </nav>
  );
}
