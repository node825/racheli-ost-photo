import type * as React from 'react';

import { cn } from '@/lib/cn';

import { fieldClassName } from './input';

/**
 * A styled native select: keyboard-complete, RTL-aware and good on phones without extra JavaScript.
 * Options are passed as children (<option>), exactly like the native element.
 */
export function Select({ className, children, ...props }: React.ComponentProps<'select'>) {
  return (
    <select className={cn(fieldClassName, 'cursor-pointer appearance-auto', className)} {...props}>
      {children}
    </select>
  );
}
