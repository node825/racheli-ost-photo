import { useRef, type KeyboardEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';

import { PhotoImage } from '@/components/common/PhotoGrid';
import { SharePhotoButton } from '@/components/common/SharePhotoButton';
import { Button } from '@/components/ui/button';
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogTitle,
} from '@/components/ui/dialog';
import { useLanguage, useLocalizedPath } from '@/hooks/useLanguage';
import { directionOf } from '@/i18n';
import type { PhotoDto } from '@/types/api';

interface LightboxProps {
  photos: PhotoDto[];
  /** Index of the open photo, or null when closed. */
  index: number | null;
  onClose: () => void;
  onNavigate: (index: number) => void;
}

/**
 * Keyboard-complete large view: Escape closes (Radix), the arrow keys move along the reading direction,
 * focus stays inside, and the "book a session" link carries the parent straight to the form.
 */
export function Lightbox({ photos, index, onClose, onNavigate }: LightboxProps) {
  const { t } = useTranslation();
  const language = useLanguage();
  const localized = useLocalizedPath();
  const photo = index === null ? null : photos[index];
  const total = photos.length;

  // The grid button that opened the lightbox. Radix returns focus to a DialogTrigger on close, but this
  // dialog is opened from the grid without one, so the opener is remembered here and focused by hand.
  const openerRef = useRef<HTMLElement | null>(null);

  const previous = () => index !== null && onNavigate((index - 1 + total) % total);
  const next = () => index !== null && onNavigate((index + 1) % total);

  function onKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    const rtl = directionOf(language) === 'rtl';
    const forwardKey = rtl ? 'ArrowLeft' : 'ArrowRight';
    const backwardKey = rtl ? 'ArrowRight' : 'ArrowLeft';

    if (event.key === forwardKey) {
      event.preventDefault();
      next();
    } else if (event.key === backwardKey) {
      event.preventDefault();
      previous();
    }
  }

  return (
    <Dialog open={photo !== null} onOpenChange={(open) => !open && onClose()}>
      <DialogContent
        onKeyDown={onKeyDown}
        onOpenAutoFocus={() => {
          openerRef.current =
            document.activeElement instanceof HTMLElement ? document.activeElement : null;
        }}
        onCloseAutoFocus={(event) => {
          event.preventDefault();
          openerRef.current?.focus();
        }}
        className="flex max-h-[calc(100vh-32px)] w-[min(100vw-24px,1100px)] flex-col gap-4 bg-ink p-4 text-ground sm:p-6"
      >
        {photo && (
          <>
            <DialogTitle className="sr-only">{photo.alt || t('common.photoAlt')}</DialogTitle>
            <DialogDescription className="sr-only">
              {t('category.counter', { index: (index ?? 0) + 1, total })}
            </DialogDescription>

            <div className="flex min-h-0 flex-1 items-center justify-center">
              <PhotoImage
                photo={photo}
                loading="eager"
                sizes="90vw"
                className="max-h-[70vh] max-w-full rounded-[24px]"
                imageClassName="max-h-[70vh] w-auto object-contain"
              />
            </div>

            <div className="flex flex-wrap items-center justify-between gap-3">
              <p className="m-0 text-[15px] text-ground/80">
                {photo.alt} · {t('category.counter', { index: (index ?? 0) + 1, total })}
              </p>
              <div className="flex flex-wrap items-center gap-2">
                {total > 1 && (
                  <>
                    <Button variant="outlineLight" size="sm" onClick={previous}>
                      {t('common.previous')}
                    </Button>
                    <Button variant="outlineLight" size="sm" onClick={next}>
                      {t('common.next')}
                    </Button>
                  </>
                )}
                <SharePhotoButton photo={photo} />
                <Button asChild variant="primary" size="sm">
                  <Link to={localized('booking')}>{t('category.lightboxBook')}</Link>
                </Button>
                <DialogClose asChild>
                  <Button variant="outlineLight" size="sm">
                    {t('common.close')}
                  </Button>
                </DialogClose>
              </div>
            </div>
          </>
        )}
      </DialogContent>
    </Dialog>
  );
}
