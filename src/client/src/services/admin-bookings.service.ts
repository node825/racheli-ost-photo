import { request } from '@/api/http-client';
import type { Language } from '@/i18n';
import type {
  BookingRequestDto,
  BookingStatus,
  ChangeBookingStatusRequest,
  PagedBookingRequests,
  UpdateBookingNotesRequest,
} from '@/types/api';

export const ADMIN_BOOKINGS_PAGE_SIZE = 20;

export interface AdminBookingListParams {
  status: BookingStatus | null;
  page: number;
  pageSize?: number;
  /** A field name, `-` prefix for descending (`preferredDate`, `status`); the default is newest first. */
  sort?: string;
}

const BASE_PATH = '/api/v1/admin/booking-requests';

function bookingPath(id: string): string {
  return `${BASE_PATH}/${encodeURIComponent(id)}`;
}

export const adminBookingsService = {
  /** Booking requests by status, paged, newest first unless sorted otherwise. */
  list: (params: AdminBookingListParams, language: Language, signal?: AbortSignal) =>
    request<PagedBookingRequests>(BASE_PATH, {
      query: {
        status: params.status ?? undefined,
        page: params.page,
        pageSize: params.pageSize ?? ADMIN_BOOKINGS_PAGE_SIZE,
        sort: params.sort,
        lang: language,
      },
      signal,
    }),

  /** One request with its `allowedTransitions`, so the UI offers only legal status changes. */
  byId: (id: string, language: Language, signal?: AbortSignal) =>
    request<BookingRequestDto>(bookingPath(id), { query: { lang: language }, signal }),

  /** Moves the request along its state machine; an illegal step answers 409 `booking.invalid_transition`. */
  changeStatus: (id: string, status: BookingStatus, language: Language) =>
    request<BookingRequestDto>(`${bookingPath(id)}/status`, {
      method: 'PATCH',
      body: { status } satisfies ChangeBookingStatusRequest,
      query: { lang: language },
    }),

  /** Internal notes the parent never sees; null clears them. */
  updateNotes: (id: string, adminNotes: string | null, language: Language) =>
    request<BookingRequestDto>(`${bookingPath(id)}/notes`, {
      method: 'PUT',
      body: { adminNotes } satisfies UpdateBookingNotesRequest,
      query: { lang: language },
    }),
};
