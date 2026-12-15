import type * as React from 'react';

import { cn } from '@/lib/cn';

export function Skeleton({ className, ...props }: React.ComponentProps<'div'>) {
  return (
    <div
      aria-hidden="true"
      className={cn('animate-pulse rounded-[18px] bg-line', className)}
      {...props}
    />
  );
}
