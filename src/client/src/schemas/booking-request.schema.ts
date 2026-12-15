import { z } from 'zod';

import type { Language } from '@/i18n';
import { todayIsoDate } from '@/lib/format';
import type { CreateBookingRequestCommand } from '@/types/api';

/** Mirrors the server's Israeli phone pattern exactly (Application/Common/Validation/Patterns.cs). */
export const ISRAELI_PHONE = /^0(5\d|[2-4]|[8-9])-?\d{7}$/;

// Every message is an i18n key under `errors`; the server's validator uses the same keys, so a field
// error from either side renders the same text next to the same field.
export const bookingRequestSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(1, 'booking.full_name.required')
    .max(100, 'booking.full_name.too_long'),
  phone: z
    .string()
    .trim()
    .min(1, 'booking.phone.required')
    .regex(ISRAELI_PHONE, 'booking.phone.invalid'),
  email: z.union([
    z.literal(''),
    z.string().trim().email('booking.email.invalid').max(200, 'booking.email.too_long'),
  ]),
  packageId: z.string(),
  preferredDate: z
    .string()
    .refine((value) => value === '' || value >= todayIsoDate(), 'booking.preferred_date.past'),
  childrenCount: z
    .string()
    .refine(
      (value) => value === '' || (/^\d+$/.test(value) && Number(value) >= 1 && Number(value) <= 20),
      'booking.children_count.out_of_range',
    ),
  childrenAges: z.string().trim().max(100, 'booking.children_ages.too_long'),
  message: z.string().trim().max(2000, 'booking.message.too_long'),
});

export type BookingFormValues = z.infer<typeof bookingRequestSchema>;

export const emptyBookingForm: BookingFormValues = {
  fullName: '',
  phone: '',
  email: '',
  packageId: '',
  preferredDate: '',
  childrenCount: '',
  childrenAges: '',
  message: '',
};

/** Turns the form's strings into the API command: empty strings become null, the language becomes the enum name. */
export function toBookingCommand(
  values: BookingFormValues,
  language: Language,
): CreateBookingRequestCommand {
  const orNull = (value: string) => (value.trim() === '' ? null : value.trim());

  return {
    fullName: values.fullName.trim(),
    phone: values.phone.trim(),
    email: orNull(values.email),
    packageId: orNull(values.packageId),
    preferredDate: orNull(values.preferredDate),
    childrenCount: values.childrenCount.trim() === '' ? null : Number(values.childrenCount),
    childrenAges: orNull(values.childrenAges),
    message: orNull(values.message),
    language: language === 'he' ? 'He' : 'En',
  };
}
