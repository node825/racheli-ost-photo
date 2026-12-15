import { describe, expect, it } from 'vitest';

import en from '@/i18n/locales/en.json';
import he from '@/i18n/locales/he.json';

/** Flattens a locale object into dotted keys, folding plural suffixes so he/en can be compared. */
function keysOf(value: unknown, prefix = ''): string[] {
  if (typeof value !== 'object' || value === null) {
    return [prefix.replace(/_(one|two|few|many|other)$/, '')];
  }

  return Object.entries(value).flatMap(([key, child]) =>
    keysOf(child, prefix ? `${prefix}.${key}` : key),
  );
}

describe('locale files', () => {
  it('have the same keys in Hebrew and English', () => {
    const heKeys = new Set(keysOf(he));
    const enKeys = new Set(keysOf(en));

    expect([...heKeys].filter((key) => !enKeys.has(key))).toEqual([]);
    expect([...enKeys].filter((key) => !heKeys.has(key))).toEqual([]);
  });

  it('keep every error code the server emits translatable', () => {
    const errorKeys = Object.keys(he.errors);

    for (const code of [
      'validation.failed',
      'booking.phone.invalid',
      'category.not_found',
      'rate_limit.exceeded',
      'server.unhandled',
    ]) {
      expect(errorKeys).toContain(code);
    }
  });
});
