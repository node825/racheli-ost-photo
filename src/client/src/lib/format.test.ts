import { describe, expect, it } from 'vitest';

import { formatCountdown } from '@/lib/format';

describe('formatCountdown', () => {
  it.each([
    [90, '1:30'],
    [5, '0:05'],
    [900, '15:00'],
    [0, '0:00'],
    [59, '0:59'],
    [60, '1:00'],
  ])('formats %i seconds as %s', (seconds, expected) => {
    expect(formatCountdown(seconds)).toBe(expected);
  });

  it('never shows a negative or fractional time', () => {
    expect(formatCountdown(-4)).toBe('0:00');
    expect(formatCountdown(89.6)).toBe('1:29');
  });
});
