import { useTranslation } from 'react-i18next';

import { PhotoPlaceholder } from '@/components/common/PhotoPlaceholder';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import { useAdminPhotos } from '@/hooks/useAdminPhotos';
import { cn } from '@/lib/cn';
import { mediaUrlFor } from '@/lib/env';
import type { PhotoDto } from '@/types/api';

interface PublishedPhotoPickerProps {
  /** Selected photo ids in selection order. */
  value: string[];
  onChange: (next: string[]) => void;
  /**
   * How many photos may be selected at once. With a limit of one a click swaps the selection; with a
   * larger limit a click past it is refused and `onRefused` fires so the caller can explain.
   */
  max: number;
  onRefused?: () => void;
  /** Names the grid for assistive technology, for example "Hero photos". */
  label: string;
  disabled?: boolean | undefined;
}

/**
 * A grid of every published photo as toggle buttons. Only published photos can be chosen anywhere on the
 * site (hero, testimonial portrait), so one picker serves both. Selected photos show their position.
 */
export function PublishedPhotoPicker({
  value,
  onChange,
  max,
  onRefused,
  label,
  disabled,
}: PublishedPhotoPickerProps) {
  const { t } = useTranslation();
  const photos = useAdminPhotos({ categorySlug: null, status: 'Published' });

  if (photos.isPending) {
    return <PickerSkeleton />;
  }

  if (photos.isError) {
    return (
      <div role="alert" className="flex flex-wrap items-center gap-3 text-sm text-ink-muted">
        <span>{t('admin.content.photoPicker.loadFailed')}</span>
        <Button variant="ghost" size="sm" onClick={() => void photos.refetch()}>
          {t('common.tryAgain')}
        </Button>
      </div>
    );
  }

  const items = photos.data.items;

  if (items.length === 0) {
    return <p className="m-0 text-sm text-ink-muted">{t('admin.content.photoPicker.empty')}</p>;
  }

  function toggle(photo: PhotoDto) {
    if (value.includes(photo.id)) {
      onChange(value.filter((id) => id !== photo.id));
      return;
    }

    if (max === 1) {
      onChange([photo.id]);
      return;
    }

    if (value.length >= max) {
      onRefused?.();
      return;
    }

    onChange([...value, photo.id]);
  }

  return (
    <div
      role="group"
      aria-label={label}
      className="grid grid-cols-[repeat(auto-fill,minmax(84px,1fr))] gap-2.5"
    >
      {items.map((photo, index) => {
        const position = value.indexOf(photo.id);
        const selected = position >= 0;

        return (
          <button
            key={photo.id}
            type="button"
            aria-pressed={selected}
            aria-label={photo.alt || t('common.photoAlt')}
            disabled={disabled}
            onClick={() => toggle(photo)}
            className={cn(
              'relative aspect-[4/5] min-h-11 overflow-hidden rounded-[14px] border-[3px] transition-colors disabled:cursor-not-allowed disabled:opacity-60',
              selected ? 'border-accent' : 'border-transparent hover:border-line-strong',
            )}
          >
            <PhotoPlaceholder index={index} className="absolute inset-0 rounded-none" />
            <img
              src={mediaUrlFor(photo.urls.thumb)}
              alt=""
              loading="lazy"
              width={photo.width}
              height={photo.height}
              className="absolute inset-0 size-full object-cover"
            />
            {selected && max > 1 && (
              <span
                aria-hidden="true"
                className="absolute start-1.5 top-1.5 min-w-6 rounded-full bg-ink px-1.5 text-center text-[12px] leading-6 font-semibold text-ground"
              >
                {position + 1}
              </span>
            )}
          </button>
        );
      })}
    </div>
  );
}

function PickerSkeleton() {
  return (
    <div aria-busy="true" className="grid grid-cols-[repeat(auto-fill,minmax(84px,1fr))] gap-2.5">
      {Array.from({ length: 6 }, (_, index) => (
        <Skeleton key={index} className="aspect-[4/5] rounded-[14px]" />
      ))}
    </div>
  );
}
