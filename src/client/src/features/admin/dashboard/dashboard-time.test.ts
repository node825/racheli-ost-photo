import { describe, expect, it } from 'vitest';

import { formatEyebrowDate, formatShortDate, greetingPeriodOf } from './dashboard-time';

describe('greetingPeriodOf', () => {
  it.each([
    [0, 'evening'],
    [4, 'evening'],
    [5, 'morning'],
    [11, 'morning'],
    [12, 'afternoon'],
    [17, 'afternoon'],
    [18, 'evening'],
    [23, 'evening'],
  ] as const)('reads %i:00 as %s', (hour, expected) => {
    expect(greetingPeriodOf(new Date(2026, 9, 21, hour, 15))).toBe(expected);
  });
});

describe('formatEyebrowDate', () => {
  it('names the weekday and writes the numeric date per language', () => {
    const wednesday = new Date(2026, 9, 21);

    expect(formatEyebrowDate(wednesday, 'en')).toBe('Wednesday, 21/10/2026');
    expect(formatEyebrowDate(wednesday, 'he')).toMatch(/, 21\.10\.2026$/);
  });
});

describe('formatShortDate', () => {
  it('formats an ISO date without shifting the day', () => {
    expect(formatShortDate('2026-11-02', 'he')).toBe('2.11.2026');
    expect(formatShortDate('2026-11-02', 'en')).toBe('02/11/2026');
  });

  it('returns a malformed value untouched', () => {
    expect(formatShortDate('soon', 'he')).toBe('soon');
  });
});
