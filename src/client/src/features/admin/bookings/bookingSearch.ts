import { isBookingStatus } from '@/components/common/BookingStatusChip';
import type { BookingStatus } from '@/types/api';

/**
 * The screen's state lives in the URL so a filtered page or an open request can be shared and reloaded:
 * `?status=New` (the dashboard links here), `?page=2`, `?id=<guid>`. Defaults are left out of the URL.
 */
export interface BookingSearch {
  status: BookingStatus | null;
  page: number;
  id: string | null;
}

const PARAM = { status: 'status', page: 'page', id: 'id' } as const;

export function readBookingSearch(params: URLSearchParams): BookingSearch {
  const status = params.get(PARAM.status);
  const page = Number.parseInt(params.get(PARAM.page) ?? '', 10);
  const id = params.get(PARAM.id);

  return {
    status: status !== null && isBookingStatus(status) ? status : null,
    page: Number.isInteger(page) && page > 0 ? page : 1,
    id: id ? id : null,
  };
}

export function writeBookingSearch(search: BookingSearch): URLSearchParams {
  const params = new URLSearchParams();

  if (search.status) {
    params.set(PARAM.status, search.status);
  }

  if (search.page > 1) {
    params.set(PARAM.page, String(search.page));
  }

  if (search.id) {
    params.set(PARAM.id, search.id);
  }

  return params;
}

/** The `search` of a link to this state: `?status=New&page=2`, or an empty string for the defaults. */
export function bookingSearchString(search: BookingSearch): string {
  const query = writeBookingSearch(search).toString();
  return query ? `?${query}` : '';
}
