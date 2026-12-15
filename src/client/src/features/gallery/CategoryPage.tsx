import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useParams } from 'react-router';

import { CategoryBackground } from '@/components/common/Backgrounds';
import { CtaBand } from '@/components/common/CtaBand';
import { DancingHeading } from '@/components/common/DancingHeading';
import { EmptyState } from '@/components/common/EmptyState';
import { Eyebrow } from '@/components/common/Eyebrow';
import { Lightbox } from '@/components/common/Lightbox';
import { PhotoGrid } from '@/components/common/PhotoGrid';
import { QueryBoundary } from '@/components/common/QueryBoundary';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import { useCategories, useCategory } from '@/hooks/useCategories';
import { useLocalizedPath } from '@/hooks/useLanguage';
import { usePageTitle } from '@/hooks/usePageTitle';
import { usePhotos } from '@/hooks/usePhotos';
import { cn } from '@/lib/cn';

/** Screen 3 (docs/design/screens/03-category.html): title, chips, 4-column masonry, load more, lightbox. */
export function CategoryPage() {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  const { slug = '' } = useParams<{ slug: string }>();

  return (
    <>
      <QueryBoundary fallback={<CategorySkeleton />}>
        <CategoryHeader slug={slug} />
        <CategoryPhotos slug={slug} />
      </QueryBoundary>
      <CtaBand
        title={t('category.ctaTitle')}
        buttonLabel={t('category.ctaButton')}
        to={localized('packages')}
      />
    </>
  );
}

function CategoryHeader({ slug }: { slug: string }) {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  const { data: category } = useCategory(slug);
  const { data: categories } = useCategories();
  usePageTitle(category.name);

  const [firstLetter, ...rest] = category.name;
  const title = `[${firstLetter ?? ''}]${rest.join('')}`;

  return (
    <section className="relative overflow-hidden pt-12 pb-8">
      <CategoryBackground />
      <div className="container-content relative flex flex-col gap-3.5">
        <Eyebrow className="flex items-center gap-2">
          <Link to={localized('gallery')} className="hover:underline">
            {t('category.breadcrumbGallery')}
          </Link>
          <span aria-hidden="true" className="inline-block rtl:-scale-x-100">
            &rsaquo;
          </span>
          <span className="text-ink">{category.name}</span>
        </Eyebrow>
        <DancingHeading
          text={title}
          letterColors={['sea']}
          className="display-1 lg:text-[112px] lg:leading-none"
        />
        {category.description && <p className="lead m-0 max-w-[620px]">{category.description}</p>}

        <nav aria-label={t('nav.gallery')} className="mt-2.5 flex flex-wrap gap-2.5">
          {categories.map((item) => (
            <Button
              key={item.id}
              asChild
              size="chip"
              variant={item.slug === category.slug ? 'chipActive' : 'chip'}
              className="font-semibold"
            >
              <Link
                to={localized(`gallery/${item.slug}`)}
                aria-current={item.slug === category.slug ? 'page' : undefined}
              >
                {item.name}
              </Link>
            </Button>
          ))}
        </nav>
      </div>
    </section>
  );
}

function CategoryPhotos({ slug }: { slug: string }) {
  const { t } = useTranslation();
  const { data, fetchNextPage, hasNextPage, isFetchingNextPage } = usePhotos(slug);
  const [openIndex, setOpenIndex] = useState<number | null>(null);

  const photos = data.pages.flatMap((page) => page.items);
  const total = data.pages[0]?.totalCount ?? 0;

  if (photos.length === 0) {
    return (
      <section className="container-content pt-6 pb-16">
        <EmptyState text={t('category.empty')} />
      </section>
    );
  }

  return (
    <>
      <section className="container-content pt-6 pb-12">
        <PhotoGrid photos={photos} onOpen={setOpenIndex} />
      </section>

      <section className="container-content flex flex-col items-center gap-4 pb-16">
        {hasNextPage && (
          <Button
            variant="outline"
            size="sm"
            className={cn('min-h-12 px-7', isFetchingNextPage && 'opacity-70')}
            disabled={isFetchingNextPage}
            onClick={() => void fetchNextPage()}
          >
            {isFetchingNextPage ? t('common.loading') : t('common.loadMore')}
          </Button>
        )}
        <p className="m-0 text-sm text-accent">
          {t('common.showing', { shown: photos.length, total })}
        </p>
      </section>

      <Lightbox
        photos={photos}
        index={openIndex}
        onClose={() => setOpenIndex(null)}
        onNavigate={setOpenIndex}
      />
    </>
  );
}

function CategorySkeleton() {
  return (
    <section className="container-content flex flex-col gap-6 py-12">
      <Skeleton className="h-4 w-32" />
      <Skeleton className="h-24 w-full max-w-md" />
      <Skeleton className="h-6 w-full max-w-xl" />
      <div className="grid grid-cols-2 gap-3.5 lg:grid-cols-4">
        {Array.from({ length: 8 }, (_, index) => (
          <Skeleton key={index} className={index % 2 === 0 ? 'aspect-[3/4]' : 'aspect-square'} />
        ))}
      </div>
    </section>
  );
}
