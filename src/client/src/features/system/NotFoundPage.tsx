import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';

import { Eyebrow } from '@/components/common/Eyebrow';
import { CloudVector } from '@/components/common/Vectors';
import { Button } from '@/components/ui/button';
import { useLocalizedPath } from '@/hooks/useLanguage';
import { usePageTitle } from '@/hooks/usePageTitle';

export function NotFoundPage() {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  usePageTitle(t('notFound.title'));

  return (
    <section className="container-content flex flex-col items-center gap-5 py-20 text-center">
      <CloudVector className="size-28" />
      <Eyebrow>404</Eyebrow>
      <h1 className="display-2 m-0">{t('notFound.title')}</h1>
      <p className="lead m-0 max-w-lg">{t('notFound.text')}</p>
      <div className="flex flex-wrap justify-center gap-3">
        <Button asChild variant="primary">
          <Link to={localized()}>{t('common.backHome')}</Link>
        </Button>
        <Button asChild variant="outline">
          <Link to={localized('gallery')}>{t('common.toGallery')}</Link>
        </Button>
      </div>
    </section>
  );
}
