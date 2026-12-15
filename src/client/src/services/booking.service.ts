import { request } from '@/api/http-client';
import type { BookingRequestCreatedDto, CreateBookingRequestCommand } from '@/types/api';

export const bookingService = {
  /** Sends the public booking form. The server answers 201 with the reference code (RO-nnnn). */
  create: (command: CreateBookingRequestCommand) =>
    request<BookingRequestCreatedDto>('/api/v1/booking-requests', {
      method: 'POST',
      body: command,
    }),
};
