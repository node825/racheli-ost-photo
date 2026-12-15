import { useState } from 'react';

import { PhotoPlaceholder } from '@/components/common/PhotoPlaceholder';
import { cn } from '@/lib/cn';
import { mediaUrlFor } from '@/lib/env';
import type { CategoryDto } from '@/types/api';

// Physical corners from the reference screens, written as logical corners so they mirror in English.

/** Home page category cards (24 px corners, one 72 px corner), in the order of the five cards. */
const homeCorners = [
  'rounded-[24px] rounded-es-[72px]',
  'rounded-[24px] rounded-se-[72px]',
  'rounded-[24px] rounded-ss-[72px]',
  'rounded-[24px] rounded-ee-[72px]',
  'rounded-[24px] rounded-se-[72px] rounded-es-[72px]',
] as const;

/** Gallery page cards: the two large ones get a 110 px corner, the small ones 90 px. */
const galleryCorners = [
  'rounded-[28px] rounded-es-[110px]',
  'rounded-[28px] rounded-se-[110px]',
  'rounded-[28px] rounded-ee-[90px]',
  'rounded-[28px] rounded-se-[90px]',
  'rounded-[28px] rounded-ss-[90px]',
] as const;

export function homeCornerClassName(index: number): string {
  return homeCorners[index % homeCorners.length] ?? homeCorners[0];
}

export function galleryCornerClassName(index: number): string {
  return galleryCorners[index % galleryCorners.length] ?? galleryCorners[0];
}

interface CategoryCoverProps {
  category: CategoryDto;
  index: number;
  className?: string;
  sizes?: string;
}

/** A category's cover photo cropped to the card, or the pastel placeholder until one is published. */
export function CategoryCover({ category, index, className, sizes }: CategoryCoverProps) {
  const [failed, setFailed] = useState(false);
  const cover = category.coverPhoto;

  if (!cover || failed) {
    return <PhotoPlaceholder index={index} angle={170} className={cn('w-full', className)} />;
  }

  return (
    <div
      className={cn('w-full overflow-hidden', className)}
      style={{ backgroundColor: cover.dominantColorHex }}
    >
      <img
        src={mediaUrlFor(cover.urls.medium)}
        srcSet={`${mediaUrlFor(cover.urls.thumb)} 400w, ${mediaUrlFor(cover.urls.medium)} 1200w`}
        sizes={sizes ?? '(min-width: 1024px) 20vw, 45vw'}
        width={cover.width}
        height={cover.height}
        alt={cover.alt}
        loading="lazy"
        decoding="async"
        onError={() => setFailed(true)}
        className="h-full w-full object-cover transition-transform duration-200 group-hover:scale-[1.02]"
      />
    </div>
  );
}
