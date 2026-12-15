import { useTranslation } from 'react-i18next';

import { Button } from '@/components/ui/button';
import { cn } from '@/lib/cn';

interface ReorderControlsProps {
  onMoveUp: () => void;
  onMoveDown: () => void;
  canMoveUp: boolean;
  canMoveDown: boolean;
  /** Names the item in the accessible labels, for example the category name. */
  itemLabel: string;
  className?: string;
}

/**
 * The keyboard and touch half of reordering: two 44 px buttons next to a draggable row.
 * Tests drive these, since synthetic drag events say little about real browsers.
 */
export function ReorderControls({
  onMoveUp,
  onMoveDown,
  canMoveUp,
  canMoveDown,
  itemLabel,
  className,
}: ReorderControlsProps) {
  const { t } = useTranslation();

  return (
    <div className={cn('flex items-center gap-1', className)}>
      <Button
        variant="ghost"
        size="icon"
        onClick={onMoveUp}
        disabled={!canMoveUp}
        aria-label={t('admin.common.moveUp', { item: itemLabel })}
      >
        <Chevron direction="up" />
      </Button>
      <Button
        variant="ghost"
        size="icon"
        onClick={onMoveDown}
        disabled={!canMoveDown}
        aria-label={t('admin.common.moveDown', { item: itemLabel })}
      >
        <Chevron direction="down" />
      </Button>
    </div>
  );
}

/** A plain chevron; the project uses no icon library. */
function Chevron({ direction }: { direction: 'up' | 'down' }) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 20 20"
      className={cn('size-5', direction === 'down' && 'rotate-180')}
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <path d="M5 12.5 10 7.5l5 5" />
    </svg>
  );
}
