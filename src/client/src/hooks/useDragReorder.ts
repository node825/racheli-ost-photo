import { useCallback, useState, type DragEvent } from 'react';

import type { SortOrderItem } from '@/types/api';

export interface Identified {
  id: string;
}

export interface DragReorderItemProps {
  draggable: true;
  onDragStart: (event: DragEvent<HTMLElement>) => void;
  onDragOver: (event: DragEvent<HTMLElement>) => void;
  onDrop: (event: DragEvent<HTMLElement>) => void;
  onDragEnd: () => void;
}

export interface DragReorder {
  /** The id being dragged, so the row can show a lifted style; null between drags. */
  draggingId: string | null;
  /** Spread on each row that can be dragged and dropped on. */
  itemProps: (id: string) => DragReorderItemProps;
  moveUp: (id: string) => void;
  moveDown: (id: string) => void;
  canMoveUp: (id: string) => boolean;
  canMoveDown: (id: string) => boolean;
}

/**
 * Reordering without a library: native HTML5 drag and drop for the mouse, plus move up and
 * move down for the keyboard and for phones, where dragging is clumsy. Every move hands the full new order
 * to `onReorder`; the screen persists it with its reorder mutation (see `toSortOrderItems`).
 */
export function useDragReorder<T extends Identified>(
  items: readonly T[],
  onReorder: (next: T[]) => void,
): DragReorder {
  const [draggingId, setDraggingId] = useState<string | null>(null);

  const indexOf = useCallback((id: string) => items.findIndex((item) => item.id === id), [items]);

  const move = useCallback(
    (from: number, to: number) => {
      if (from < 0 || to < 0 || to >= items.length || from === to) {
        return;
      }

      const next = [...items];
      const [moved] = next.splice(from, 1);
      next.splice(to, 0, moved as T);
      onReorder(next);
    },
    [items, onReorder],
  );

  const itemProps = useCallback(
    (id: string): DragReorderItemProps => ({
      draggable: true,
      onDragStart: (event) => {
        // Firefox starts a drag only when some data is set; the id is as good as anything.
        event.dataTransfer.setData('text/plain', id);
        event.dataTransfer.effectAllowed = 'move';
        setDraggingId(id);
      },
      onDragOver: (event) => {
        // Without this the browser refuses the drop.
        event.preventDefault();
        event.dataTransfer.dropEffect = 'move';
      },
      onDrop: (event) => {
        event.preventDefault();
        const sourceId = draggingId ?? event.dataTransfer.getData('text/plain');
        move(indexOf(sourceId), indexOf(id));
        setDraggingId(null);
      },
      onDragEnd: () => setDraggingId(null),
    }),
    [draggingId, indexOf, move],
  );

  return {
    draggingId,
    itemProps,
    moveUp: (id) => move(indexOf(id), indexOf(id) - 1),
    moveDown: (id) => move(indexOf(id), indexOf(id) + 1),
    canMoveUp: (id) => indexOf(id) > 0,
    canMoveDown: (id) => indexOf(id) >= 0 && indexOf(id) < items.length - 1,
  };
}

/** The body of every reorder endpoint: each id with its new position, counted from zero. */
export function toSortOrderItems(items: readonly Identified[]): SortOrderItem[] {
  return items.map((item, index) => ({ id: item.id, sortOrder: index }));
}
