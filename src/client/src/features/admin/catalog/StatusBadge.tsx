import type * as React from 'react';

import { cn } from '@/lib/cn';

type BadgeTone = 'sage' | 'butter' | 'sky' | 'lilac' | 'line';

// Pastels appear in badges only as backgrounds; the text stays ink.
const toneClassName: Record<BadgeTone, string> = {
  sage: 'bg-sage',
  butter: 'bg-butter',
  sky: 'bg-sky',
  lilac: 'bg-lilac',
  line: 'bg-line',
};

interface StatusBadgeProps extends React.ComponentProps<'span'> {
  tone: BadgeTone;
}

/** The pill badge of the admin references: active in sage, highlighted in butter, off in line. */
export function StatusBadge({ tone, className, ...props }: StatusBadgeProps) {
  return (
    <span
      className={cn(
        'inline-flex items-center rounded-full px-3 py-1 text-[13px] leading-[1.3] font-semibold whitespace-nowrap text-ink',
        toneClassName[tone],
        className,
      )}
      {...props}
    />
  );
}
