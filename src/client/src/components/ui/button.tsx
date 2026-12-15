import { Slot } from '@radix-ui/react-slot';
import { cva, type VariantProps } from 'class-variance-authority';
import type * as React from 'react';

import { cn } from '@/lib/cn';

// Fully rounded pills, 44-52 px tall. One accent colour for the primary action.
const buttonVariants = cva(
  'inline-flex items-center justify-center gap-2 rounded-full font-semibold whitespace-nowrap transition-colors disabled:pointer-events-none disabled:opacity-50',
  {
    variants: {
      variant: {
        primary: 'bg-accent text-accent-foreground hover:opacity-90',
        dark: 'bg-ink text-ground hover:bg-ink-soft',
        outline: 'border border-ink bg-transparent text-ink hover:bg-ink hover:text-ground',
        outlineLight:
          'border border-ground bg-transparent text-ground hover:bg-ground hover:text-ink',
        butter: 'bg-butter text-ink hover:opacity-90',
        ghost: 'bg-transparent text-ink hover:text-accent',
        chip: 'bg-surface text-ink hover:bg-ink hover:text-ground',
        chipActive: 'bg-ink text-ground',
      },
      size: {
        md: 'min-h-[52px] px-7 text-[17px]',
        sm: 'min-h-[44px] px-5 text-base',
        chip: 'min-h-[40px] px-[18px] text-[15px]',
        icon: 'size-11',
      },
    },
    defaultVariants: {
      variant: 'primary',
      size: 'md',
    },
  },
);

export interface ButtonProps
  extends React.ComponentProps<'button'>, VariantProps<typeof buttonVariants> {
  /** Render the styles on the child element (for example a router Link) instead of a <button>. */
  asChild?: boolean;
}

export function Button({ className, variant, size, asChild = false, type, ...props }: ButtonProps) {
  const Component = asChild ? Slot : 'button';

  return (
    <Component
      className={cn(buttonVariants({ variant, size, className }))}
      type={asChild ? undefined : (type ?? 'button')}
      {...props}
    />
  );
}

export { buttonVariants };
