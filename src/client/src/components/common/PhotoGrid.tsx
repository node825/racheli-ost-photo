import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { cn } from '@/lib/cn';
import { mediaUrlFor } from '@/lib/env';
import type { PhotoDto } from '@/types/api';

interface PhotoImageProps {
  photo: PhotoDto;
  /** The `sizes` hint for srcset; defaults to a quarter of the viewport on desktop, half on phones. */
  sizes?: string;
  loading?: 'lazy' | 'eager';
  className?: string;
  imageClassName?: string;
}

/**
 * One photo: `<img srcset>` with the three WebP variants, lazy loading, and width/height from the DTO so
 * nothing shifts while it loads. The dominant colour fills the box before (or instead of) the image.
 */
export function PhotoImage({
  photo,
  sizes,
  loading = 'lazy',
  className,
  imageClassName,
}: PhotoImageProps) {
  const { t } = useTranslation();
  const [failed, setFailed] = useState(false);

  return (
    <div
      className={cn('relative overflow-hidden rounded-[18px]', className)}
      style={{
        backgroundColor: photo.dominantColorHex,
        aspectRatio: `${photo.width} / ${photo.height}`,
      }}
    >
      {!failed && (
        <img
          src={mediaUrlFor(photo.urls.medium)}
          srcSet={`${mediaUrlFor(photo.urls.thumb)} 400w, ${mediaUrlFor(photo.urls.medium)} 1200w, ${mediaUrlFor(photo.urls.large)} 2000w`}
          sizes={sizes ?? '(min-width: 1024px) 25vw, 50vw'}
          width={photo.width}
          height={photo.height}
          alt={photo.alt || t('common.photoAlt')}
          loading={loading}
          decoding="async"
          onError={() => setFailed(true)}
          className={cn('block h-full w-full object-cover', imageClassName)}
        />
      )}
    </div>
  );
}

interface PhotoGridProps {
  photos: PhotoDto[];
  onOpen?: (index: number) => void;
  className?: string;
}

/** The 4-column masonry of the category page (2 columns on phones). Each tile opens the lightbox. */
export function PhotoGrid({ photos, onOpen, className }: PhotoGridProps) {
  const { t } = useTranslation();

  return (
    <div className={cn('columns-2 gap-[14px] lg:columns-4', className)}>
      {photos.map((photo, index) => (
        <button
          key={photo.id}
          type="button"
          onClick={() => onOpen?.(index)}
          aria-label={`${t('category.openPhoto')}: ${photo.alt || t('common.photoAlt')}`}
          className="mb-[14px] block w-full break-inside-avoid rounded-[18px] text-start transition-opacity hover:opacity-95"
        >
          <PhotoImage photo={photo} />
        </button>
      ))}
    </div>
  );
}
