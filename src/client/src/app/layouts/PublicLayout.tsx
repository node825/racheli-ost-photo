import { useTranslation } from 'react-i18next';
import { Outlet } from 'react-router';

import { MobileBar } from '@/app/layouts/MobileBar';
import { SiteFooter } from '@/app/layouts/SiteFooter';
import { SiteHeader } from '@/app/layouts/SiteHeader';
import { OfflineBanner } from '@/components/common/OfflineBanner';
import { WhatsAppButton } from '@/components/common/WhatsAppButton';
import { Toaster } from '@/components/ui/toaster';
import { useOptionalSiteSettings } from '@/hooks/useSiteSettings';
import { mediaUrlFor } from '@/lib/env';

/** The public shell: header, page, footer, floating WhatsApp on desktop and the sticky bar on phones. */
export function PublicLayout() {
  const { t } = useTranslation();
  const settings = useOptionalSiteSettings();

  return (
    <div className="flex min-h-screen flex-col bg-ground text-ink">
      <a
        href="#main"
        className="sr-only z-50 rounded-full bg-ink px-5 py-3 text-ground focus:not-sr-only focus:fixed focus:start-4 focus:top-4"
      >
        {t('nav.skipToContent')}
      </a>
      <OfflineBanner />
      <SiteHeader />
      <main id="main" className="relative isolate flex flex-1 flex-col pb-24 lg:pb-0">
        {settings?.backgroundPhoto && (
          // The background photo chosen in the admin, faded almost to the ground colour so text stays AA.
          <div
            aria-hidden="true"
            className="pointer-events-none absolute inset-0 -z-10 bg-cover bg-center opacity-[0.12]"
            style={{
              backgroundImage: `url("${mediaUrlFor(settings.backgroundPhoto.urls.large)}")`,
            }}
          />
        )}
        <Outlet />
      </main>
      <SiteFooter settings={settings} />
      <MobileBar whatsAppNumber={settings?.whatsAppNumber} />
      {settings && <WhatsAppButton number={settings.whatsAppNumber} />}
      <Toaster />
    </div>
  );
}
