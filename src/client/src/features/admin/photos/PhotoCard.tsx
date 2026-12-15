import { useTranslation } from 'react-i18next';

import { ReorderControls } from '@/components/common/ReorderControls';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import type { DragReorder } from '@/hooks/useDragReorder';
import { cn } from '@/lib/cn';
import { mediaUrlFor } from '@/lib/env';
import type { PhotoDto } from '@/types/api';

/** A small pill in a pastel: pastels appear in badges, never as text. */
export function StatusBadge({
  tone,
  children,
  className,
}: {
  tone: 'published' | 'unpublished' | 'featured';
  children: string;
  className?: string;
}) {
  return (
    <span
      className={cn(
        'inline-block rounded-full px-2 py-0.5 text-xs font-semibold text-ink',
        tone === 'published' && 'bg-sage',
        tone === 'unpublished' && 'bg-butter',
        tone === 'featured' && 'bg-lilac',
        className,
      )}
    >
      {children}
    </span>
  );
}

interface PhotoCardProps {
  photo: PhotoDto;
  categoryName: string;
  selected: boolean;
  editing: boolean;
  onToggleSelected: (selected: boolean) => void;
  onEdit: () => void;
  /** Null when the grid cannot be reordered (more than one category on screen). */
  reorder: DragReorder | null;
}

/**
 * One tile of the admin grid (docs/design/screens/10-admin-photos.html): the thumbnail on its dominant
 * colour, a checkbox for the bulk actions, the status and featured badges, and the edit and reorder
 * controls. The whole card is the drag handle; the arrows are the keyboard and touch path.
 */
export function PhotoCard({
  photo,
  categoryName,
  selected,
  editing,
  onToggleSelected,
  onEdit,
  reorder,
}: PhotoCardProps) {
  const { t } = useTranslation();
  const label = photo.alt || t('common.photoAlt');
  const dragging = reorder?.draggingId === photo.id;

  return (
    <li
      {...(reorder ? reorder.itemProps(photo.id) : {})}
      data-selected={selected}
      className={cn(
        'flex flex-col overflow-hidden rounded-[16px] bg-surface transition-opacity',
        selected
          ? 'border-2 border-accent'
          : editing
            ? 'border-2 border-ink'
            : 'border border-line',
        reorder && 'cursor-grab',
        dragging && 'opacity-50',
      )}
    >
      <div
        className="relative aspect-square"
        style={{ backgroundColor: photo.dominantColorHex || undefined }}
      >
        <img
          src={mediaUrlFor(photo.urls.thumb)}
          width={photo.width}
          height={photo.height}
          alt={label}
          loading="lazy"
          decoding="async"
          className="block size-full object-cover"
        />
        <div className="absolute start-1.5 top-1.5 flex size-11 items-center justify-center rounded-[12px] bg-surface/80">
          <Checkbox
            checked={selected}
            onCheckedChange={(checked) => onToggleSelected(checked === true)}
            aria-label={t('admin.photos.grid.select', { item: label })}
          />
        </div>
        {photo.isFeatured && (
          <StatusBadge tone="featured" className="absolute end-1.5 top-2.5">
            {t('admin.photos.grid.featured')}
          </StatusBadge>
        )}
      </div>

      <div className="flex items-center justify-between gap-2 px-2.5 pt-2 text-xs">
        <span className="truncate">{categoryName}</span>
        <StatusBadge tone={photo.isPublished ? 'published' : 'unpublished'}>
          {photo.isPublished ? t('admin.common.published') : t('admin.common.unpublished')}
        </StatusBadge>
      </div>

      <div className="flex items-center justify-between gap-1 px-1">
        <Button
          variant="ghost"
          size="sm"
          onClick={onEdit}
          aria-label={t('admin.photos.grid.edit', { item: label })}
          aria-pressed={editing}
          className="px-3 text-sm"
        >
          {t('admin.common.edit')}
        </Button>
        {reorder && (
          <div className="flex items-center">
            <GripMark />
            <ReorderControls
              itemLabel={label}
              canMoveUp={reorder.canMoveUp(photo.id)}
              canMoveDown={reorder.canMoveDown(photo.id)}
              onMoveUp={() => reorder.moveUp(photo.id)}
              onMoveDown={() => reorder.moveDown(photo.id)}
            />
          </div>
        )}
      </div>
    </li>
  );
}

/** Six dots that say "this can be dragged"; drawn inline, since the project uses no icon library. */
function GripMark() {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 12 20"
      className="size-5 text-ink-muted"
      fill="currentColor"
    >
      <circle cx="3.5" cy="4" r="1.6" />
      <circle cx="8.5" cy="4" r="1.6" />
      <circle cx="3.5" cy="10" r="1.6" />
      <circle cx="8.5" cy="10" r="1.6" />
      <circle cx="3.5" cy="16" r="1.6" />
      <circle cx="8.5" cy="16" r="1.6" />
    </svg>
  );
}
