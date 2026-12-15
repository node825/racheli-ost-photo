import { useMutation } from '@tanstack/react-query';

import { bookingService } from '@/services/booking.service';

/** Sends the booking form. The caller maps ApiError field errors back onto the form. */
export function useCreateBookingRequest() {
  return useMutation({
    mutationFn: bookingService.create,
  });
}
