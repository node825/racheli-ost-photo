import { useTranslation } from 'react-i18next';
import { Link, useLocation } from 'react-router';

import { whatsAppLink } from '@/components/common/WhatsAppButton';
import { Button } from '@/components/ui/button';
import { useLocalizedPath } from '@/hooks/useLanguage';

interface MobileBarProps {
  whatsAppNumber: string | undefined;
}

/** Sticky bottom bar on phones: "book" plus WhatsApp. Hidden on the booking page itself. */
export function MobileBar({ whatsAppNumber }: MobileBarProps) {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  const location = useLocation();

  if (location.pathname.endsWith('/booking')) {
    return null;
  }

  return (
    <div className="fixed inset-x-0 bottom-0 z-40 flex gap-2.5 bg-[linear-gradient(180deg,rgba(251,247,242,0),#FBF7F2_40%)] px-5 pt-3.5 pb-5 lg:hidden">
      <Button asChild variant="primary" className="flex-1 text-base">
        <Link to={localized('booking')}>{t('common.book')}</Link>
      </Button>
      {whatsAppNumber && (
        <a
          href={whatsAppLink(whatsAppNumber)}
          target="_blank"
          rel="noopener noreferrer"
          aria-label={t('common.whatsappAria')}
          className="inline-flex min-h-[52px] w-[52px] items-center justify-center rounded-full bg-ink font-label text-sm tracking-[0.05em] text-ground"
        >
          WA
        </a>
      )}
    </div>
  );
}
