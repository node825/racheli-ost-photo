import { useTranslation } from 'react-i18next';
import { Link, useLocation } from 'react-router';

import { useLanguage } from '@/hooks/useLanguage';
import { otherLanguage } from '@/i18n';
import { cn } from '@/lib/cn';

interface LanguageSwitchProps {
  className?: string;
}

/** Switches to the other language on the same page: `/he/gallery` becomes `/en/gallery`. */
export function LanguageSwitch({ className }: LanguageSwitchProps) {
  const { t } = useTranslation();
  const language = useLanguage();
  const location = useLocation();
  const target = otherLanguage(language);
  const pathname = location.pathname.replace(/^\/(he|en)(?=\/|$)/, `/${target}`);

  return (
    <Link
      to={{ pathname, search: location.search }}
      hrefLang={target}
      lang={target}
      aria-label={t('nav.switchLanguageAria')}
      className={cn(
        'inline-flex min-h-[44px] items-center justify-center rounded-full border border-ink px-4 text-sm font-semibold text-ink transition-colors hover:bg-ink hover:text-ground',
        className,
      )}
    >
      {t('nav.switchLanguage')}
    </Link>
  );
}
