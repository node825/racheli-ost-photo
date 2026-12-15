import { useTranslation } from 'react-i18next';

import { Logo } from '@/components/common/Logo';
import { whatsAppLink } from '@/components/common/WhatsAppButton';
import type { SiteSettingsDto } from '@/types/api';

interface SiteFooterProps {
  settings: SiteSettingsDto | undefined;
}

/** Ink footer with the white logo, contact links and the rights line. */
export function SiteFooter({ settings }: SiteFooterProps) {
  const { t } = useTranslation();
  const linkClassName =
    'font-label text-[15px] tracking-[0.06em] transition-colors hover:text-blossom';

  return (
    <footer className="bg-ink text-ground">
      <div className="container-content flex flex-wrap items-center justify-between gap-4 py-10 text-sm font-light">
        <Logo variant="light" size="footer" alt={t('meta.siteName')} />

        <nav aria-label={t('footer.accessibility')} className="flex flex-wrap items-center gap-6">
          {settings?.instagram && (
            <a
              href={`https://instagram.com/${settings.instagram.replace(/^@/, '')}`}
              target="_blank"
              rel="noopener noreferrer"
              className={linkClassName}
            >
              {t('footer.instagram')}
            </a>
          )}
          {settings?.whatsAppNumber && (
            <a
              href={whatsAppLink(settings.whatsAppNumber)}
              target="_blank"
              rel="noopener noreferrer"
              className={linkClassName}
            >
              {t('footer.whatsapp')}
            </a>
          )}
          <span className={linkClassName}>{t('footer.accessibility')}</span>
        </nav>

        <p className="m-0">{t('footer.rights', { year: new Date().getFullYear() })}</p>
      </div>
    </footer>
  );
}
