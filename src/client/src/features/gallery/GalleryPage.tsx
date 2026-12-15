import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';

import { GalleryBackground } from '@/components/common/Backgrounds';
import { CtaBand } from '@/components/common/CtaBand';
import { DancingHeading } from '@/components/common/DancingHeading';
import { Eyebrow } from '@/components/common/Eyebrow';
import { QueryBoundary } from '@/components/common/QueryBoundary';
import { Skeleton } from '@/components/ui/skeleton';
import { CategoryCover, galleryCornerClassName } from '@/features/gallery/CategoryCover';
import { useCategories } from '@/hooks/useCategories';
import { useLocalizedPath } from '@/hooks/useLanguage';
import { usePageTitle } from '@/hooks/usePageTitle';
import { cn } from '@/lib/cn';

/** Screen 2 (docs/design/screens/02-gallery.html): two large category cards, three small ones, a CTA band. */
export function GalleryPage() {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  usePageTitle(t('nav.gallery'));

  return (
    <>
      <QueryBoundary fallback={<GallerySkeleton />}>
        <GalleryContent />
      </QueryBoundary>
      <CtaBand
        title={t('gallery.ctaTitle')}
        buttonLabel={t('common.book')}
        to={localized('booking')}
      />
    </>
  );
}

function GalleryContent() {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  const { data: categories } = useCategories();
  const totalPhotos = categories.reduce((sum, category) => sum + category.publishedPhotoCount, 0);

  return (
    <>
      <section className="relative overflow-hidden pt-12 pb-6">
        <GalleryBackground />
        <div className="container-content relative flex flex-col gap-3">
          <Eyebrow>{t('gallery.eyebrow')}</Eyebrow>
          <DancingHeading text={t('gallery.title')} className="display-1 lg:text-[80px]" />
          <p className="lead m-0 max-w-[620px]">
            {t('gallery.lead', { categories: categories.length, photos: totalPhotos })}
          </p>
        </div>
      </section>

      <section className="container-content grid grid-cols-1 gap-[18px] pt-6 pb-[72px] sm:grid-cols-6">
        {categories.map((category, index) => {
          const large = index < 2;

          return (
            <Link
              key={category.id}
              to={localized(`gallery/${category.slug}`)}
              className={cn(
                'group relative flex flex-col justify-end overflow-hidden p-6 text-ink',
                large
                  ? 'min-h-[320px] sm:col-span-3 lg:min-h-[420px] lg:p-7'
                  : 'min-h-[260px] sm:col-span-2 lg:min-h-[320px]',
                galleryCornerClassName(index),
              )}
            >
              <CategoryCover
                category={category}
                index={index}
                sizes="(min-width: 1024px) 50vw, 100vw"
                className="absolute inset-0 h-full rounded-none"
              />
              {category.coverPhoto && (
                <div
                  aria-hidden="true"
                  className="absolute inset-0 bg-[linear-gradient(180deg,rgba(58,50,54,0)_40%,rgba(58,50,54,0.55))]"
                />
              )}
              <div
                className={cn(
                  'relative flex flex-col gap-1.5',
                  category.coverPhoto && 'text-ground',
                )}
              >
                <span
                  className={cn(
                    'font-display leading-none font-medium',
                    large ? 'text-[36px] lg:text-[44px]' : 'text-[30px] lg:text-[36px]',
                  )}
                >
                  {category.name}
                </span>
                <span className="text-[15px] font-light">
                  {category.publishedPhotoCount > 0
                    ? t('common.photosCount', { count: category.publishedPhotoCount })
                    : t('common.comingSoon')}
                  {category.description ? ` · ${category.description}` : ''}
                </span>
              </div>
            </Link>
          );
        })}
      </section>
    </>
  );
}

function GallerySkeleton() {
  return (
    <section className="container-content flex flex-col gap-6 py-12">
      <Skeleton className="h-4 w-24" />
      <Skeleton className="h-20 w-full max-w-lg" />
      <div className="grid grid-cols-1 gap-[18px] sm:grid-cols-6">
        <Skeleton className="min-h-[320px] sm:col-span-3" />
        <Skeleton className="min-h-[320px] sm:col-span-3" />
        <Skeleton className="min-h-[260px] sm:col-span-2" />
        <Skeleton className="min-h-[260px] sm:col-span-2" />
        <Skeleton className="min-h-[260px] sm:col-span-2" />
      </div>
    </section>
  );
}
