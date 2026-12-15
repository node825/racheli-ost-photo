import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';

/** Sets the document title to "<page> · Racheli Ostrov" (or the site name alone on the home page). */
export function usePageTitle(page?: string): void {
  const { t } = useTranslation();

  useEffect(() => {
    document.title = page ? t('meta.pageTitle', { page }) : t('meta.siteName');
  }, [page, t]);
}
