import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import i18next from 'i18next';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { applyLanguage, DEFAULT_LANGUAGE } from '@/i18n';
import { findTimeout, jsonResponse, publicFixtures, renderPublicApp } from '@/test/public-app';

// The language switch inside the public shell (header and mobile menu), through the real routes:
// the link keeps the rest of the path and the query, and LanguageLayout flips <html lang> and <html dir>.

const he = i18next.getFixedT('he');
const en = i18next.getFixedT('en');

function answer(url: URL): Response {
  switch (url.pathname) {
    case '/api/v1/site-settings':
      return jsonResponse(publicFixtures.settings);
    case '/api/v1/packages':
      return jsonResponse(publicFixtures.packages);
    case '/api/v1/categories':
      return jsonResponse(publicFixtures.categories);
    case '/api/v1/categories/outdoor':
      return jsonResponse(publicFixtures.categories[0]);
    case '/api/v1/photos':
      return jsonResponse(publicFixtures.emptyPage);
    default:
      return jsonResponse({ status: 404, errorCode: 'resource.not_found', traceId: 't' }, 404);
  }
}

const fetchMock = vi.fn((input: RequestInfo | URL) =>
  Promise.resolve(answer(new URL(String(input)))),
);

/** The header's switch (the mobile menu renders a second one with the same label). */
const switchLink = (label: string) => screen.getAllByRole('link', { name: label })[0]!;

describe('LanguageSwitch', () => {
  const user = userEvent.setup();

  beforeEach(async () => {
    fetchMock.mockClear();
    vi.stubGlobal('fetch', fetchMock);
    await applyLanguage(DEFAULT_LANGUAGE);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    document.title = '';
  });

  it('points at the same page in the other language, with hreflang and the query kept', async () => {
    renderPublicApp('/he/packages?ref=home');
    await screen.findByText(he('packages.popular'), undefined, findTimeout);

    const link = switchLink(he('nav.switchLanguageAria'));

    expect(link).toHaveAttribute('href', '/en/packages?ref=home');
    expect(link).toHaveAttribute('hreflang', 'en');
    expect(link).toHaveAttribute('lang', 'en');
    expect(link).toHaveTextContent(he('nav.switchLanguage'));
  });

  it('navigates from /he to /en, turns the document LTR, and back again', async () => {
    const router = renderPublicApp('/he/packages?ref=home');
    await screen.findByText(he('packages.popular'), undefined, findTimeout);
    expect(document.documentElement.dir).toBe('rtl');
    expect(document.documentElement.lang).toBe('he');

    await user.click(switchLink(he('nav.switchLanguageAria')));

    await waitFor(() => expect(document.documentElement.dir).toBe('ltr'));
    expect(document.documentElement.lang).toBe('en');
    expect(i18next.language).toBe('en');
    expect(router.state.location.pathname).toBe('/en/packages');
    expect(router.state.location.search).toBe('?ref=home');
    expect(
      await screen.findByText(en('packages.popular'), undefined, findTimeout),
    ).toBeInTheDocument();
    await waitFor(() =>
      expect(
        fetchMock.mock.calls
          .map(([input]) => new URL(String(input)))
          .filter((url) => url.pathname === '/api/v1/packages')
          .map((url) => url.searchParams.get('lang')),
      ).toContain('en'),
    );

    await user.click(switchLink(en('nav.switchLanguageAria')));

    await waitFor(() => expect(document.documentElement.dir).toBe('rtl'));
    expect(document.documentElement.lang).toBe('he');
    expect(router.state.location.pathname).toBe('/he/packages');
    expect(router.state.location.search).toBe('?ref=home');
  });

  it('keeps a nested path such as a category when switching', async () => {
    const router = renderPublicApp('/en/gallery/outdoor');
    const link = await screen.findByRole(
      'link',
      { name: en('nav.switchLanguageAria') },
      findTimeout,
    );
    await waitFor(() => expect(document.documentElement.dir).toBe('ltr'));

    expect(link).toHaveAttribute('href', '/he/gallery/outdoor');
    await user.click(link);

    await waitFor(() => expect(document.documentElement.dir).toBe('rtl'));
    expect(router.state.location.pathname).toBe('/he/gallery/outdoor');
  });
});
