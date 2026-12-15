import type * as React from 'react';

import { cn } from '@/lib/cn';

export const fieldClassName =
  'w-full min-h-[46px] rounded-input border border-line-strong bg-ground px-[14px] py-3 text-base font-normal text-ink placeholder:text-ink-muted transition-colors focus-visible:border-accent aria-[invalid=true]:border-accent disabled:cursor-not-allowed disabled:opacity-60';

export function Input({ className, ...props }: React.ComponentProps<'input'>) {
  return <input className={cn(fieldClassName, className)} {...props} />;
}
