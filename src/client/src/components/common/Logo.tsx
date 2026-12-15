import { cn } from '@/lib/cn';

interface LogoProps {
  /** Dark signature on light surfaces (header, login); white on ink (footer, admin sidebar). */
  variant?: 'dark' | 'light';
  /** Crops the PNG's built-in padding to the sizes used in the reference screens. */
  size?: 'header' | 'mobile' | 'footer' | 'login';
  alt: string;
  className?: string;
}

const sizeClassName = {
  header: 'h-[120px] w-[220px] -my-9',
  mobile: 'h-[90px] w-[170px] -my-[26px]',
  footer: 'h-[110px] w-[200px] -my-[30px]',
  login: 'h-[130px] w-[240px] -mt-[30px] -mb-[34px]',
} as const;

export function Logo({ variant = 'dark', size = 'header', alt, className }: LogoProps) {
  return (
    <img
      src={variant === 'dark' ? '/logo-dark.png' : '/logo-light.png'}
      alt={alt}
      className={cn('object-cover object-center select-none', sizeClassName[size], className)}
      draggable={false}
    />
  );
}
