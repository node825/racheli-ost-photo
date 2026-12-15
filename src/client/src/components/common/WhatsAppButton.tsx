import { useTranslation } from 'react-i18next';

import { cn } from '@/lib/cn';

export function whatsAppLink(number: string): string {
  return `https://wa.me/${number.replace(/\D/g, '')}`;
}

interface WhatsAppButtonProps {
  /** International digits only, e.g. 972534199158 (from site settings). */
  number: string;
  variant?: 'floating' | 'inline';
  className?: string;
}

/** The WhatsApp entry point: a text pill, no icon. Floating on desktop; the mobile bottom bar has its own. */
export function WhatsAppButton({ number, variant = 'floating', className }: WhatsAppButtonProps) {
  const { t } = useTranslation();

  return (
    <a
      href={whatsAppLink(number)}
      target="_blank"
      rel="noopener noreferrer"
      aria-label={t('common.whatsappAria')}
      className={cn(
        'inline-flex min-h-[52px] items-center justify-center rounded-full bg-ink px-6 font-label text-[15px] tracking-[0.05em] text-ground transition-colors hover:bg-ink-soft',
        variant === 'floating' && 'fixed end-6 bottom-6 z-40 hidden lg:inline-flex',
        className,
      )}
    >
      {t('common.whatsapp')}
    </a>
  );
}
