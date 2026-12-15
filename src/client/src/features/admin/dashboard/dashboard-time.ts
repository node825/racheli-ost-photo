import type { Language } from '@/i18n';
import { localeOf } from '@/lib/format';

export type GreetingPeriod = 'morning' | 'afternoon' | 'evening';

// Hour boundaries of the greeting, in the admin's local time.
const MORNING_STARTS_AT = 5;
const AFTERNOON_STARTS_AT = 12;
const EVENING_STARTS_AT = 18;

/** Which greeting fits the time of day; the small hours still belong to the evening before. */
export function greetingPeriodOf(now: Date): GreetingPeriod {
  const hour = now.getHours();

  if (hour < MORNING_STARTS_AT || hour >= EVENING_STARTS_AT) {
    return 'evening';
  }

  return hour < AFTERNOON_STARTS_AT ? 'morning' : 'afternoon';
}

/** Today for the eyebrow above the greeting: weekday and numeric date in the admin language. */
export function formatEyebrowDate(date: Date, language: Language): string {
  return new Intl.DateTimeFormat(localeOf(language), {
    weekday: 'long',
    day: 'numeric',
    month: 'numeric',
    year: 'numeric',
  }).format(date);
}

/**
 * An ISO date-only value (yyyy-mm-dd) as the dense numeric date of the admin tables ("2.11.2026"). The
 * parts are parsed by hand like `formatDate` in lib/format.ts, so the day never shifts with the time zone.
 */
export function formatShortDate(isoDate: string, language: Language): string {
  const [year, month, day] = isoDate.split('-').map(Number);

  if (!year || !month || !day) {
    return isoDate;
  }

  return new Intl.DateTimeFormat(localeOf(language), {
    day: 'numeric',
    month: 'numeric',
    year: 'numeric',
  }).format(new Date(year, month - 1, day));
}
