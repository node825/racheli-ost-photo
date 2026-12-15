import { describe, expect, it } from 'vitest';

import {
  bookingRequestSchema,
  emptyBookingForm,
  toBookingCommand,
} from '@/schemas/booking-request.schema';

describe('bookingRequestSchema', () => {
  const valid = { ...emptyBookingForm, fullName: 'Test Parent', phone: '053-1234567' };

  it('accepts a minimal valid form', () => {
    expect(bookingRequestSchema.safeParse(valid).success).toBe(true);
  });

  it.each(['12345', '053123456', '0612345678', '+972531234567'])(
    'rejects phone %s with the shared code',
    (phone) => {
      const result = bookingRequestSchema.safeParse({ ...valid, phone });

      expect(result.success).toBe(false);
      expect(result.success ? [] : result.error.issues.map((issue) => issue.message)).toContain(
        'booking.phone.invalid',
      );
    },
  );

  it.each(['052-1234567', '0521234567', '02-6543210', '08-9876543'])(
    'accepts phone %s',
    (phone) => {
      expect(bookingRequestSchema.safeParse({ ...valid, phone }).success).toBe(true);
    },
  );

  it('rejects a preferred date in the past', () => {
    const result = bookingRequestSchema.safeParse({ ...valid, preferredDate: '2000-01-01' });

    expect(result.success).toBe(false);
    expect(result.success ? [] : result.error.issues.map((issue) => issue.message)).toContain(
      'booking.preferred_date.past',
    );
  });

  it('rejects an out-of-range children count and accepts an empty one', () => {
    expect(bookingRequestSchema.safeParse({ ...valid, childrenCount: '21' }).success).toBe(false);
    expect(bookingRequestSchema.safeParse({ ...valid, childrenCount: '' }).success).toBe(true);
  });
});

describe('toBookingCommand', () => {
  it('turns empty strings into nulls and the language into the enum name', () => {
    const command = toBookingCommand(
      { ...emptyBookingForm, fullName: ' Test Parent ', phone: '053-1234567', childrenCount: '2' },
      'he',
    );

    expect(command).toEqual({
      fullName: 'Test Parent',
      phone: '053-1234567',
      email: null,
      packageId: null,
      preferredDate: null,
      childrenCount: 2,
      childrenAges: null,
      message: null,
      language: 'He',
    });
  });
});
