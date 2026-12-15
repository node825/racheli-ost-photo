import type * as React from 'react';

import { cn } from '@/lib/cn';

// The pastel gradient pairs the reference screens use where a photo will go.
export const PASTEL_GRADIENTS: ReadonlyArray<readonly [string, string]> = [
  ['#F7C5A2', '#F6DC8C'],
  ['#A8C3A0', '#BFD9EA'],
  ['#F4B8C1', '#CDB8E0'],
  ['#BFD9EA', '#A8C3A0'],
  ['#F6DC8C', '#F7C5A2'],
  ['#CDB8E0', '#F4B8C1'],
];

export function pastelGradient(index: number, angle = 165): string {
  const pair = PASTEL_GRADIENTS[index % PASTEL_GRADIENTS.length] ?? PASTEL_GRADIENTS[0]!;
  return `linear-gradient(${angle}deg, ${pair[0]}, ${pair[1]})`;
}

interface PhotoPlaceholderProps extends React.ComponentProps<'div'> {
  index?: number;
  angle?: number;
}

/**
 * Stands in for a photo that is not published yet (the seed starts with none), and sits behind every
 * real image as its loading state. Decorative: pastels only, never text.
 */
export function PhotoPlaceholder({
  index = 0,
  angle,
  className,
  style,
  ...props
}: PhotoPlaceholderProps) {
  return (
    <div
      aria-hidden="true"
      className={cn('rounded-[18px]', className)}
      style={{ background: pastelGradient(index, angle), ...style }}
      {...props}
    />
  );
}
