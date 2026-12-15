import type * as React from 'react';

import { cn } from '@/lib/cn';

import { Label } from './label';

interface FormFieldProps {
  id: string;
  label: string;
  /** Translated error text; rendered under the field and announced to screen readers. */
  error?: string | undefined;
  hint?: string | undefined;
  className?: string;
  children: React.ReactNode;
}

/** Label above, control, then the error line: the layout of every form in the reference screens. */
export function FormField({ id, label, error, hint, className, children }: FormFieldProps) {
  return (
    <div className={cn('flex flex-col gap-1.5', className)}>
      <Label htmlFor={id}>{label}</Label>
      {children}
      {error ? (
        <p id={`${id}-error`} role="alert" className="text-[13px] font-semibold text-accent">
          {error}
        </p>
      ) : hint ? (
        <p id={`${id}-hint`} className="text-[13px] text-ink-muted">
          {hint}
        </p>
      ) : null}
    </div>
  );
}

/** The aria attributes a control inside FormField should spread. */
export function fieldAria(id: string, error?: string | undefined, hint?: string | undefined) {
  return {
    id,
    'aria-invalid': error ? true : undefined,
    'aria-describedby': error ? `${id}-error` : hint ? `${id}-hint` : undefined,
  } as const;
}
