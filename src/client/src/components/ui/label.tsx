import type * as React from 'react';

import { cn } from '@/lib/cn';

export function Label({ className, ...props }: React.ComponentProps<'label'>) {
  // The control association (htmlFor) arrives through props; the rule cannot see it on a spread.
  // eslint-disable-next-line jsx-a11y/label-has-associated-control
  return <label className={cn('text-sm font-semibold text-ink', className)} {...props} />;
}
