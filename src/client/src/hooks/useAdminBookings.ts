import {
  keepPreviousData,
  useMutation,
  useQuery,
  useQueryClient,
  useSuspenseQuery,
  type QueryClient,
} from '@tanstack/react-query';

import { queryKeys, type AdminBookingFilters } from '@/api/query-keys';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { adminBookingsService } from '@/services/admin-bookings.service';
import type { BookingStatus } from '@/types/api';

/**
 * The paged booking table. Not a Suspense query on purpose: a status chip or a page change swaps the key,
 * and the previous rows stay on screen until the next page arrives instead of a skeleton flashing in.
 */
export function useAdminBookings(filters: AdminBookingFilters) {
  const language = useCurrentLanguage();

  return useQuery({
    queryKey: queryKeys.admin.bookings.list(filters, language),
    queryFn: ({ signal }) => adminBookingsService.list(filters, language, signal),
    placeholderData: keepPreviousData,
  });
}

/** One request for the detail panel, with the status changes the state machine allows from here. */
export function useAdminBooking(id: string) {
  const language = useCurrentLanguage();

  return useSuspenseQuery({
    queryKey: queryKeys.admin.bookings.byId(id, language),
    queryFn: ({ signal }) => adminBookingsService.byId(id, language, signal),
  });
}

/** A status or notes change reaches every booking list and detail, and the dashboard's request counters. */
async function invalidateBookingCaches(queryClient: QueryClient): Promise<void> {
  await Promise.all([
    queryClient.invalidateQueries({ queryKey: queryKeys.admin.bookings.all }),
    queryClient.invalidateQueries({ queryKey: queryKeys.admin.dashboard.root }),
  ]);
}

export interface ChangeBookingStatusVariables {
  id: string;
  status: BookingStatus;
}

/** The ApiError 409 `booking.invalid_transition` is left to the screen, which only offers legal moves. */
export function useChangeBookingStatus() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: ({ id, status }: ChangeBookingStatusVariables) =>
      adminBookingsService.changeStatus(id, status, language),
    onSuccess: () => invalidateBookingCaches(queryClient),
  });
}

export interface UpdateBookingNotesVariables {
  id: string;
  adminNotes: string | null;
}

export function useUpdateBookingNotes() {
  const queryClient = useQueryClient();
  const language = useCurrentLanguage();

  return useMutation({
    mutationFn: ({ id, adminNotes }: UpdateBookingNotesVariables) =>
      adminBookingsService.updateNotes(id, adminNotes, language),
    onSuccess: () => invalidateBookingCaches(queryClient),
  });
}
