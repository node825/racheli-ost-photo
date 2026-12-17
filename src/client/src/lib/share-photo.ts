import { mediaUrlFor } from '@/lib/env';
import type { PhotoDto } from '@/types/api';

/**
 * - `shared`: handed to the app the visitor picked.
 * - `cancelled`: the visitor closed the share sheet.
 * - `copied`: this browser cannot share files, so the photo's link is on the clipboard instead.
 * - `ready`: the download outlasted the browser's click permission; the file is kept, so a second click shares it.
 */
export type ShareOutcome = 'shared' | 'cancelled' | 'copied' | 'ready';

const FILE_NAME = 'racheli-ost-photo.jpg';
const JPEG_TYPE = 'image/jpeg';
const JPEG_QUALITY = 0.92;

/** The last file prepared, so sharing the same photo again opens the share sheet immediately. */
let prepared: { photoId: string; file: File } | null = null;

/** Shares the photo itself as a file through the device's share sheet, or copies its link. Throws on failure. */
export async function sharePhoto(photo: PhotoDto): Promise<ShareOutcome> {
  const url = new URL(mediaUrlFor(photo.urls.large), window.location.origin);

  // Decided before any download: the clipboard, like the share sheet, only works right after a click.
  if (!canShareFiles()) {
    await navigator.clipboard.writeText(url.href);
    return 'copied';
  }

  if (prepared?.photoId !== photo.id) {
    prepared = { photoId: photo.id, file: await downloadAsJpeg(url) };
  }

  try {
    await navigator.share({ files: [prepared.file] });
    return 'shared';
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') {
      return 'cancelled';
    }
    if (error instanceof DOMException && error.name === 'NotAllowedError') {
      return 'ready';
    }
    throw error;
  }
}

function canShareFiles(): boolean {
  if (typeof navigator.share !== 'function' || typeof navigator.canShare !== 'function') {
    return false;
  }

  return navigator.canShare({ files: [new File([], FILE_NAME, { type: JPEG_TYPE })] });
}

/** The site serves WebP, which some messaging apps treat as a sticker; JPEG arrives as a photo everywhere. */
async function downloadAsJpeg(url: URL): Promise<File> {
  // With the API on another origin (development), the copy cached by <img> has no CORS headers and
  // a fetch that reuses it fails, so the cache is skipped there.
  const sameOrigin = url.origin === window.location.origin;
  const response = await fetch(url, { cache: sameOrigin ? 'default' : 'reload' });
  if (!response.ok) {
    throw new Error(`Photo download failed with status ${response.status}`);
  }

  const bitmap = await createImageBitmap(await response.blob());
  const canvas = document.createElement('canvas');
  canvas.width = bitmap.width;
  canvas.height = bitmap.height;
  const context = canvas.getContext('2d');
  if (!context) {
    throw new Error('Canvas is not available');
  }
  // JPEG has no transparency; without this, transparent pixels would turn black.
  context.fillStyle = '#fff';
  context.fillRect(0, 0, canvas.width, canvas.height);
  context.drawImage(bitmap, 0, 0);
  bitmap.close();

  const blob = await new Promise<Blob | null>((resolve) =>
    canvas.toBlob(resolve, JPEG_TYPE, JPEG_QUALITY),
  );
  if (!blob) {
    throw new Error('JPEG encoding failed');
  }

  return new File([blob], FILE_NAME, { type: JPEG_TYPE });
}
