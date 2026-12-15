import { fireEvent, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import '@/i18n';
import { ReorderControls } from '@/components/common/ReorderControls';
import { toSortOrderItems, useDragReorder, type Identified } from '@/hooks/useDragReorder';

interface Row extends Identified {
  name: string;
}

const rows: Row[] = [
  { id: 'a', name: 'First' },
  { id: 'b', name: 'Second' },
  { id: 'c', name: 'Third' },
];

/** A three-row list wired to the hook, enough to exercise buttons and drops. */
function List({ onReorder }: { onReorder: (next: Row[]) => void }) {
  const reorder = useDragReorder(rows, onReorder);

  return (
    <ul>
      {rows.map((row) => (
        <li key={row.id} data-testid={`row-${row.id}`} {...reorder.itemProps(row.id)}>
          {row.name}
          <ReorderControls
            itemLabel={row.name}
            canMoveUp={reorder.canMoveUp(row.id)}
            canMoveDown={reorder.canMoveDown(row.id)}
            onMoveUp={() => reorder.moveUp(row.id)}
            onMoveDown={() => reorder.moveDown(row.id)}
          />
        </li>
      ))}
    </ul>
  );
}

describe('useDragReorder', () => {
  it('moves a row down with the button and reports the full new order', async () => {
    const onReorder = vi.fn();
    render(<List onReorder={onReorder} />);

    await userEvent.click(screen.getAllByRole('button', { name: /First/ })[1]!);

    expect(onReorder).toHaveBeenCalledWith([rows[1], rows[0], rows[2]]);
  });

  it('disables the buttons at the ends of the list', () => {
    render(<List onReorder={vi.fn()} />);

    const [firstUp] = screen.getAllByRole('button', { name: /First/ });
    const lastDown = screen.getAllByRole('button', { name: /Third/ })[1];

    expect(firstUp).toBeDisabled();
    expect(lastDown).toBeDisabled();
  });

  it('drops a dragged row onto another row', () => {
    const onReorder = vi.fn();
    render(<List onReorder={onReorder} />);

    const dataTransfer = {
      data: new Map<string, string>(),
      setData(type: string, value: string) {
        this.data.set(type, value);
      },
      getData(type: string) {
        return this.data.get(type) ?? '';
      },
      effectAllowed: 'none',
      dropEffect: 'none',
    };

    fireEvent.dragStart(screen.getByTestId('row-c'), { dataTransfer });
    fireEvent.dragOver(screen.getByTestId('row-a'), { dataTransfer });
    fireEvent.drop(screen.getByTestId('row-a'), { dataTransfer });

    expect(onReorder).toHaveBeenCalledWith([rows[2], rows[0], rows[1]]);
  });

  it('turns an order into the reorder endpoint body', () => {
    expect(toSortOrderItems(rows)).toEqual([
      { id: 'a', sortOrder: 0 },
      { id: 'b', sortOrder: 1 },
      { id: 'c', sortOrder: 2 },
    ]);
  });
});
