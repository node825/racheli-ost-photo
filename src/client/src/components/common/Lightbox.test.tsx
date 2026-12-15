import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import i18next from 'i18next';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import type { Language } from '@/i18n';
import { findTimeout, jsonResponse, publicFixtures, renderPublicApp } from '@/test/public-app';

// The lightbox where it lives: the category page through the real routes at /:lang/gallery/outdoor with
// three fixture photos. Hebrew reads right to left, so the arrow keys swap there (ArrowLeft goes forward).

function answer(url: URL): Response {
  switch (url.pathname) {
    case '/api/v1/site-settings':
      return jsonResponse(publicFixtures.settings);
    case '/api/v1/categories':
      return jsonResponse(publicFixtures.categories);
    case '/api/v1/categories/outdoor':
      return jsonResponse(publicFixtures.categories[0]);
    case '/api/v1/photos':
      return jsonResponse({
        items: publicFixtures.photos,
        page: 1,
        pageSize: 24,
        totalCount: 3,
        totalPages: 1,
        hasMore: false,
      });
    default:
      return jsonResponse({ status: 404, errorCode: 'resource.not_found', traceId: 't' }, 404);
  }
}

const fetchMock = vi.fn((input: RequestInfo | URL) =>
  Promise.resolve(answer(new URL(String(input)))),
);

async function openPhoto(language: Language, alt: string) {
  const t = i18next.getFixedT(language);
  const trigger = await screen.findByRole(
    'button',
    { name: `${t('category.openPhoto')}: ${alt}` },
    findTimeout,
  );
  await userEvent.setup().click(trigger);
  const dialog = await screen.findByRole('dialog');
  expect(dialog).toHaveAccessibleName(alt);
  return { trigger, dialog, t };
}

describe('Lightbox', () => {
  const user = userEvent.setup();

  beforeEach(() => {
    fetchMock.mockClear();
    vi.stubGlobal('fetch', fetchMock);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    document.title = '';
  });

  it('opens on the clicked photo, moves focus inside and shows the counter and the booking link', async () => {
    renderPublicApp('/he/gallery/outdoor');
    const { dialog, t } = await openPhoto('he', 'Second');

    await waitFor(() => expect(dialog).toContainElement(document.activeElement as HTMLElement));
    expect(dialog).toHaveAccessibleDescription(t('category.counter', { index: 2, total: 3 }));
    expect(screen.getByRole('link', { name: t('category.lightboxBook') })).toHaveAttribute(
      'href',
      '/he/booking',
    );
    expect(screen.getByRole('button', { name: t('common.next') })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: t('common.previous') })).toBeInTheDocument();
  });

  it('in Hebrew ArrowLeft goes forward, ArrowRight goes back, and both wrap around', async () => {
    renderPublicApp('/he/gallery/outdoor');
    const { dialog } = await openPhoto('he', 'First');
    await waitFor(() => expect(dialog).toContainElement(document.activeElement as HTMLElement));

    await user.keyboard('{ArrowLeft}');
    expect(screen.getByRole('dialog')).toHaveAccessibleName('Second');

    await user.keyboard('{ArrowLeft}');
    expect(screen.getByRole('dialog')).toHaveAccessibleName('Third');

    await user.keyboard('{ArrowLeft}');
    expect(screen.getByRole('dialog')).toHaveAccessibleName('First');

    await user.keyboard('{ArrowRight}');
    expect(screen.getByRole('dialog')).toHaveAccessibleName('Third');
  });

  it('in English ArrowRight goes forward and ArrowLeft goes back', async () => {
    renderPublicApp('/en/gallery/outdoor');
    const { dialog, t } = await openPhoto('en', 'First');
    await waitFor(() => expect(dialog).toContainElement(document.activeElement as HTMLElement));

    await user.keyboard('{ArrowRight}');
    expect(screen.getByRole('dialog')).toHaveAccessibleName('Second');
    expect(screen.getByRole('dialog')).toHaveAccessibleDescription(
      t('category.counter', { index: 2, total: 3 }),
    );

    await user.keyboard('{ArrowLeft}');
    expect(screen.getByRole('dialog')).toHaveAccessibleName('First');
    expect(screen.getByRole('link', { name: t('category.lightboxBook') })).toHaveAttribute(
      'href',
      '/en/booking',
    );
  });

  it('moves with the next and previous buttons too', async () => {
    renderPublicApp('/he/gallery/outdoor');
    const { t } = await openPhoto('he', 'Third');

    await user.click(screen.getByRole('button', { name: t('common.next') }));
    expect(screen.getByRole('dialog')).toHaveAccessibleName('First');

    await user.click(screen.getByRole('button', { name: t('common.previous') }));
    expect(screen.getByRole('dialog')).toHaveAccessibleName('Third');
  });

  it('closes on Escape and leaves the grid in place', async () => {
    renderPublicApp('/he/gallery/outdoor');
    const { trigger, dialog } = await openPhoto('he', 'Second');
    await waitFor(() => expect(dialog).toContainElement(document.activeElement as HTMLElement));

    await user.keyboard('{Escape}');

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(trigger).toBeInTheDocument();
    expect(screen.getAllByRole('button', { name: /: (First|Second|Third)$/ })).toHaveLength(3);
  });

  it('closes from the close button as well', async () => {
    renderPublicApp('/he/gallery/outdoor');
    const { t } = await openPhoto('he', 'First');

    await user.click(screen.getByRole('button', { name: t('common.close') }));

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  });

  // The dialog is opened from the grid without a DialogTrigger, so the component remembers the opener
  // itself and focuses it on close (otherwise focus would drop to <body>).
  it('returns focus to the photo that opened it after Escape', async () => {
    renderPublicApp('/he/gallery/outdoor');
    const { trigger, dialog } = await openPhoto('he', 'Second');
    await waitFor(() => expect(dialog).toContainElement(document.activeElement as HTMLElement));

    await user.keyboard('{Escape}');

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    await waitFor(() => expect(trigger).toHaveFocus());
  });

  it('returns focus to the photo that opened it after the close button', async () => {
    renderPublicApp('/he/gallery/outdoor');
    const { trigger, t } = await openPhoto('he', 'First');

    await user.click(screen.getByRole('button', { name: t('common.close') }));

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    await waitFor(() => expect(trigger).toHaveFocus());
  });
});
