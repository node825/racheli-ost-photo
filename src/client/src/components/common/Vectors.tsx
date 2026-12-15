import { cn } from '@/lib/cn';

// The six decorative vectors from docs/design/foundations/vectors-and-backgrounds.html.
// Two palette colours each, built from basic shapes, always aria-hidden. No icon library anywhere.

interface VectorProps {
  className?: string;
}

export function SunVector({ className }: VectorProps) {
  return (
    <svg aria-hidden="true" viewBox="0 0 120 120" className={cn('size-[110px]', className)}>
      <circle cx="60" cy="60" r="30" fill="#F6DC8C" />
      <g stroke="#F7C5A2" strokeWidth="6" strokeLinecap="round">
        <line x1="60" y1="8" x2="60" y2="22" />
        <line x1="60" y1="98" x2="60" y2="112" />
        <line x1="8" y1="60" x2="22" y2="60" />
        <line x1="98" y1="60" x2="112" y2="60" />
        <line x1="23" y1="23" x2="33" y2="33" />
        <line x1="87" y1="87" x2="97" y2="97" />
        <line x1="23" y1="97" x2="33" y2="87" />
        <line x1="87" y1="33" x2="97" y2="23" />
      </g>
    </svg>
  );
}

export function LeafVector({ className }: VectorProps) {
  return (
    <svg aria-hidden="true" viewBox="0 0 120 120" className={cn('size-[110px]', className)}>
      <path d="M20 100 C 20 40, 60 15, 105 15 C 105 65, 70 100, 20 100 Z" fill="#A8C3A0" />
      <path
        d="M24 96 C 50 70, 75 45, 100 20"
        stroke="#7A9B6E"
        strokeWidth="4"
        fill="none"
        strokeLinecap="round"
      />
    </svg>
  );
}

export function FlowerVector({ className }: VectorProps) {
  return (
    <svg aria-hidden="true" viewBox="0 0 120 120" className={cn('size-[110px]', className)}>
      <g fill="#F4B8C1">
        <ellipse cx="60" cy="32" rx="16" ry="24" />
        <ellipse cx="60" cy="88" rx="16" ry="24" />
        <ellipse cx="32" cy="60" rx="24" ry="16" />
        <ellipse cx="88" cy="60" rx="24" ry="16" />
      </g>
      <circle cx="60" cy="60" r="14" fill="#F6DC8C" />
    </svg>
  );
}

export function CloudVector({ className }: VectorProps) {
  return (
    <svg aria-hidden="true" viewBox="0 0 120 120" className={cn('size-[110px]', className)}>
      <path d="M30 84 a18 18 0 0 1 4 -36 a24 24 0 0 1 46 -6 a18 18 0 0 1 12 42 Z" fill="#BFD9EA" />
    </svg>
  );
}

export function BalloonVector({ className }: VectorProps) {
  return (
    <svg aria-hidden="true" viewBox="0 0 120 120" className={cn('size-[110px]', className)}>
      <ellipse cx="60" cy="46" rx="28" ry="34" fill="#CDB8E0" />
      <path d="M60 80 L 54 90 L 66 90 Z" fill="#CDB8E0" />
      <path
        d="M60 90 C 55 100, 65 108, 58 116"
        stroke="#7A9B6E"
        strokeWidth="3"
        fill="none"
        strokeLinecap="round"
      />
    </svg>
  );
}

export function AppleVector({ className }: VectorProps) {
  return (
    <svg aria-hidden="true" viewBox="0 0 120 120" className={cn('size-[110px]', className)}>
      <path
        d="M60 40 C 40 25, 18 40, 22 70 C 26 95, 45 108, 60 100 C 75 108, 94 95, 98 70 C 102 40, 80 25, 60 40 Z"
        fill="#F7C5A2"
      />
      <path
        d="M60 40 C 62 28, 70 22, 78 20"
        stroke="#7A9B6E"
        strokeWidth="4"
        fill="none"
        strokeLinecap="round"
      />
      <path d="M66 30 C 74 20, 86 22, 90 30 C 82 36, 70 36, 66 30 Z" fill="#A8C3A0" />
    </svg>
  );
}
