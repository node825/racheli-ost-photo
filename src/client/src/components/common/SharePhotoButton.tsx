import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Button } from '@/components/ui/button';
import { toast } from '@/components/ui/toaster';
import { logger } from '@/lib/logger';
import { sharePhoto } from '@/lib/share-photo';
import type { PhotoDto } from '@/types/api';

/** Shares the open photo as a file, or copies its link where the browser cannot share files. */
export function SharePhotoButton({ photo }: { photo: PhotoDto }) {
  const { t } = useTranslation();
  const [busy, setBusy] = useState(false);

  async function share() {
    if (busy) {
      return;
    }

    setBusy(true);
    try {
      const outcome = await sharePhoto(photo);
      if (outcome === 'copied') {
        toast.success(t('category.shareCopied'));
      } else if (outcome === 'ready') {
        toast(t('category.shareReady'));
      }
    } catch (error) {
      logger.warn('Sharing a photo failed', { photoId: photo.id, error: String(error) });
      toast.error(t('category.shareFailed'));
    } finally {
      setBusy(false);
    }
  }

  // aria-disabled rather than disabled: a disabled button drops focus, and the lightbox's keys with it.
  return (
    <Button
      variant="outlineLight"
      size="sm"
      aria-disabled={busy}
      className={busy ? 'opacity-70' : undefined}
      onClick={() => void share()}
    >
      {busy ? t('category.sharing') : t('category.share')}
    </Button>
  );
}
