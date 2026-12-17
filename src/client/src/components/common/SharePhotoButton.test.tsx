import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import i18next from 'i18next';
import { MemoryRouter } from 'react-router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { SharePhotoButton } from '@/components/common/SharePhotoButton';
import { Toaster } from '@/components/ui/toaster';
import { photo } from '@/test/public-app';

const share = vi.fn<(data: ShareData) => Promise<void>>();
const fetchMock = vi.fn<typeof fetch>();

function setNavigator(name: 'share' | 'canShare', value: unknown) {
  Object.defineProperty(navigator, name, { value, configurable: true });
}

// Each test uses its own photo id: the last prepared file is kept between clicks on the same photo.
function renderButton(id: string) {
  const user = userEvent.setup();
  render(
    <MemoryRouter>
      <SharePhotoButton photo={photo(id, 'First')} />
      <Toaster />
    </MemoryRouter>,
  );
  const click = () => user.click(screen.getByRole('button', { name: i18next.t('category.share') }));
  return { click };
}

describe('SharePhotoButton', () => {
  beforeEach(() => {
    share.mockReset().mockResolvedValue(undefined);
    fetchMock.mockReset().mockImplementation(() => Promise.resolve(new Response('webp')));
    setNavigator('share', share);
    setNavigator('canShare', () => true);
    vi.stubGlobal('fetch', fetchMock);

    // jsdom decodes and encodes no images.
    vi.stubGlobal('createImageBitmap', () =>
      Promise.resolve({ width: 20, height: 10, close: () => undefined }),
    );
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({
      fillRect: () => undefined,
      drawImage: () => undefined,
    } as unknown as null);
    vi.spyOn(HTMLCanvasElement.prototype, 'toBlob').mockImplementation((callback, type) =>
      callback(new Blob(['jpeg'], { type })),
    );
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
    Reflect.deleteProperty(navigator, 'share');
    Reflect.deleteProperty(navigator, 'canShare');
  });

  it('shares the large photo as a JPEG file', async () => {
    const { click } = renderButton('s1');
    await click();

    await waitFor(() => expect(share).toHaveBeenCalledOnce());
    expect(String(fetchMock.mock.calls[0]?.[0])).toMatch(/\/media\/large\/s1\.webp$/);
    const file = share.mock.calls[0]?.[0].files?.[0];
    expect(file?.type).toBe('image/jpeg');
    expect(file?.name).toMatch(/\.jpg$/);
  });

  it('copies the link without downloading when the browser cannot share files', async () => {
    setNavigator('share', undefined);
    const { click } = renderButton('s2');
    await click();

    expect(await screen.findByText(i18next.t('category.shareCopied'))).toBeInTheDocument();
    expect(await navigator.clipboard.readText()).toMatch(/^http.*\/media\/large\/s2\.webp$/);
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('stays quiet when the visitor closes the share sheet', async () => {
    share.mockRejectedValue(new DOMException('closed', 'AbortError'));
    const { click } = renderButton('s3');
    await click();

    await waitFor(() => expect(share).toHaveBeenCalledOnce());
    expect(
      await screen.findByRole('button', { name: i18next.t('category.share') }),
    ).toBeInTheDocument();
    expect(screen.queryByText(i18next.t('category.shareFailed'))).not.toBeInTheDocument();
  });

  it('asks for a second click when the permission expired, and reuses the download', async () => {
    share.mockRejectedValueOnce(new DOMException('expired', 'NotAllowedError'));
    const { click } = renderButton('s4');
    await click();
    expect(await screen.findByText(i18next.t('category.shareReady'))).toBeInTheDocument();

    await click();
    await waitFor(() => expect(share).toHaveBeenCalledTimes(2));
    expect(fetchMock).toHaveBeenCalledOnce();
  });

  it('reports a failed download', async () => {
    fetchMock.mockImplementation(() => Promise.resolve(new Response(null, { status: 404 })));
    const { click } = renderButton('s5');
    await click();

    expect(await screen.findByText(i18next.t('category.shareFailed'))).toBeInTheDocument();
    expect(share).not.toHaveBeenCalled();
  });
});
