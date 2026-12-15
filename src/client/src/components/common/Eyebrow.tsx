import type * as React from 'react';

import { cn } from '@/lib/cn';

/** The small Varela Round label in raspberry above every page title. */
export function Eyebrow({ className, ...props }: React.ComponentProps<'p'>) {
  return <p className={cn('eyebrow m-0', className)} {...props} />;
}
