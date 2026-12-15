import type * as React from 'react';

import { cn } from '@/lib/cn';

// Admin tables: Assistant 15 px cells, Varela Round 12 px headers.
export function Table({ className, ...props }: React.ComponentProps<'table'>) {
  return (
    <div className="w-full overflow-x-auto rounded-[22px] border border-line bg-surface">
      <table
        className={cn('w-full border-collapse text-start text-[15px] font-normal', className)}
        {...props}
      />
    </div>
  );
}

export function TableHeader(props: React.ComponentProps<'thead'>) {
  return <thead {...props} />;
}

export function TableBody(props: React.ComponentProps<'tbody'>) {
  return <tbody {...props} />;
}

export function TableRow({ className, ...props }: React.ComponentProps<'tr'>) {
  return (
    <tr
      className={cn('border-b border-line last:border-b-0 hover:bg-ground', className)}
      {...props}
    />
  );
}

export function TableHead({ className, ...props }: React.ComponentProps<'th'>) {
  return (
    <th
      className={cn(
        'px-4 py-3 text-start font-label text-[12px] tracking-[0.06em] text-ink-muted',
        className,
      )}
      {...props}
    />
  );
}

export function TableCell({ className, ...props }: React.ComponentProps<'td'>) {
  return <td className={cn('px-4 py-3 align-middle', className)} {...props} />;
}
