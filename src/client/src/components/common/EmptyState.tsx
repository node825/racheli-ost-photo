import type * as React from 'react';

import { CloudVector } from '@/components/common/Vectors';
import { cn } from '@/lib/cn';

interface EmptyStateProps {
  text: string;
  action?: React.ReactNode;
  className?: string;
}

/** A calm "nothing here yet" card: a cloud, one sentence and an optional action. */
export function EmptyState({ text, action, className }: EmptyStateProps) {
  return (
    <div
      className={cn(
        'flex flex-col items-center gap-4 rounded-[28px] rounded-ee-[70px] bg-surface px-8 py-12 text-center',
        className,
      )}
    >
      <CloudVector className="size-20" />
      <p className="m-0 max-w-md text-[17px] text-ink-muted">{text}</p>
      {action}
    </div>
  );
}
