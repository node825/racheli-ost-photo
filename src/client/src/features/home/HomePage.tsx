import type { FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useNavigate } from 'react-router';

import { AboutBandBackground, HeroBackground } from '@/components/common/Backgrounds';
import { DancingHeading } from '@/components/common/DancingHeading';
import { Eyebrow } from '@/components/common/Eyebrow';
import { PhotoImage } from '@/components/common/PhotoGrid';
import { PhotoPlaceholder } from '@/components/common/PhotoPlaceholder';
import { QueryBoundary } from '@/components/common/QueryBoundary';
import { LeafVector, SunVector } from '@/components/common/Vectors';
import { Button } from '@/components/ui/button';
import { FormField } from '@/components/ui/form-field';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { Skeleton } from '@/components/ui/skeleton';
import { CategoryCover, homeCornerClassName } from '@/features/gallery/CategoryCover';
import { useCategories } from '@/hooks/useCategories';
import { useLocalizedPath } from '@/hooks/useLanguage';
import { usePackages } from '@/hooks/usePackages';
import { usePageTitle } from '@/hooks/usePageTitle';
import { useFeaturedPhotos } from '@/hooks/usePhotos';
import { useSiteSettings } from '@/hooks/useSiteSettings';
import { useTestimonials } from '@/hooks/useTestimonials';
import { splitParagraphs } from '@/lib/format';

/** Screen 1 (docs/design/screens/01-home.html and foundations/home-mobile.html). */
export function HomePage() {
  usePageTitle();

  return (
    <>
      <QueryBoundary fallback={<HeroSkeleton />}>
        <HeroSection />
      </QueryBoundary>
      <QueryBoundary fallback={<CardsSkeleton count={5} />}>
        <CategoriesSection />
      </QueryBoundary>
      <QueryBoundary fallback={<CardsSkeleton count={2} />}>
        <AboutTeaser />
      </QueryBoundary>
      <QueryBoundary fallback={<CardsSkeleton count={2} />}>
        <ContactTeaser />
      </QueryBoundary>
    </>
  );
}

function HeroSection() {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  const { data: settings } = useSiteSettings();
  const { data: featured } = useFeaturedPhotos();
  const [first, second] = featured;

  return (
    <section className="relative flex min-h-[620px] items-center overflow-hidden">
      <HeroBackground />
      <div className="container-content relative grid items-center gap-12 py-10 lg:grid-cols-2">
        <div className="flex flex-col gap-5">
          <Eyebrow>
            {t('home.eyebrow', { tagline: settings.tagline, area: settings.serviceArea })}
          </Eyebrow>
          <DancingHeading text={t('home.title')} className="display-1" />
          <p className="m-0 max-w-[480px] text-[20px] leading-[1.6] font-light">{t('home.lead')}</p>
          <div className="mt-2 flex flex-wrap gap-3.5">
            <Button asChild variant="primary">
              <Link to={localized('booking')}>{t('common.book')}</Link>
            </Button>
            <Button asChild variant="outline">
              <Link to={localized('gallery')}>{t('common.toGallery')}</Link>
            </Button>
          </div>
        </div>

        <div className="relative grid grid-cols-2 gap-3 sm:gap-[18px]">
          <div className="aspect-[3/4] overflow-hidden rounded-[18px] rounded-ss-[70px] sm:rounded-[28px] sm:rounded-ss-[120px]">
            {first ? (
              <PhotoImage
                photo={first}
                loading="eager"
                sizes="(min-width: 1024px) 25vw, 45vw"
                className="h-full rounded-none"
              />
            ) : (
              <PhotoPlaceholder className="h-full rounded-none" index={4} angle={160} />
            )}
          </div>
          <div className="mt-7 aspect-[3/4] overflow-hidden rounded-[18px] rounded-ee-[70px] sm:mt-14 sm:rounded-[28px] sm:rounded-ee-[120px]">
            {second ? (
              <PhotoImage
                photo={second}
                loading="eager"
                sizes="(min-width: 1024px) 25vw, 45vw"
                className="h-full rounded-none"
              />
            ) : (
              <PhotoPlaceholder className="h-full rounded-none" index={1} angle={160} />
            )}
          </div>
          <LeafVector className="absolute -end-8 -top-10 hidden size-[110px] lg:block" />
          <SunVector className="absolute -start-9 -bottom-5 hidden size-[90px] lg:block" />
        </div>
      </div>
    </section>
  );
}

function CategoriesSection() {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  const { data: categories } = useCategories();

  return (
    <section className="container-content flex flex-col gap-7 pt-14 pb-10 lg:pt-[72px]">
      <div className="flex flex-wrap items-baseline justify-between gap-3">
        <DancingHeading
          as="h2"
          text={t('home.categoriesTitle')}
          letterColors={['sea']}
          className="display-2"
        />
        <Link to={localized('gallery')} className="eyebrow hover:underline">
          {t('home.allGalleries')}
        </Link>
      </div>
      <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 sm:gap-[18px] lg:grid-cols-5">
        {categories.map((category, index) => (
          <Link
            key={category.id}
            to={localized(`gallery/${category.slug}`)}
            className="group flex flex-col gap-2.5"
          >
            <CategoryCover
              category={category}
              index={index}
              className={`aspect-[4/5] ${homeCornerClassName(index)}`}
            />
            <span className="font-display text-[22px] leading-tight sm:text-[30px]">
              {category.name}
            </span>
            <span className="text-[13px] text-accent">
              {category.publishedPhotoCount > 0
                ? t('common.photosCount', { count: category.publishedPhotoCount })
                : t('common.comingSoon')}
            </span>
          </Link>
        ))}
      </div>
    </section>
  );
}

function AboutTeaser() {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  const { data: settings } = useSiteSettings();
  const { data: testimonials } = useTestimonials();
  const firstParagraph = splitParagraphs(settings.about)[0];
  const testimonial = testimonials[0];

  return (
    <section className="relative mt-10 overflow-hidden py-16 lg:py-20">
      <AboutBandBackground />
      <div className="container-content relative grid items-center gap-10 lg:grid-cols-[1fr_1.4fr] lg:gap-14">
        <PhotoPlaceholder
          index={4}
          angle={150}
          className="mx-auto aspect-square w-full max-w-[360px] rounded-[50%] rounded-ee-[20%] lg:max-w-none"
        />
        <div className="flex flex-col gap-4">
          <DancingHeading
            as="h2"
            text={t('home.aboutTitle', { name: settings.photographerName })}
            className="display-2"
          />
          {firstParagraph && (
            <p className="m-0 text-[19px] leading-[1.65] font-light">{firstParagraph}</p>
          )}
          {testimonial && (
            <blockquote className="m-0 mt-2 border-s-[3px] border-accent ps-5 font-display text-[26px] leading-[1.3] font-light sm:text-[32px]">
              &ldquo;{testimonial.text}&rdquo;
              <footer className="mt-2 font-body text-sm font-semibold text-accent">
                {testimonial.authorName}
              </footer>
            </blockquote>
          )}
          <Link to={localized('about')} className="eyebrow mt-2 hover:underline">
            {t('home.aboutMore')}
          </Link>
        </div>
      </div>
    </section>
  );
}

function ContactTeaser() {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  const navigate = useNavigate();
  const { data: packages } = usePackages();

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const params = new URLSearchParams();

    for (const key of ['name', 'phone', 'package'] as const) {
      const value = form.get(key);
      if (typeof value === 'string' && value.trim()) {
        params.set(key, value.trim());
      }
    }

    void navigate({
      pathname: localized('booking'),
      search: params.toString() ? `?${params}` : '',
    });
  }

  return (
    <section className="container-content grid items-center gap-10 py-14 lg:grid-cols-2 lg:gap-14 lg:py-[72px]">
      <div className="flex flex-col gap-3.5">
        <DancingHeading
          as="h2"
          text={t('home.contactTitle')}
          letterColors={['apricot']}
          className="display-2"
        />
        <p className="m-0 text-body leading-[1.6] font-light">{t('home.contactLead')}</p>
      </div>
      <form
        onSubmit={onSubmit}
        className="flex flex-col gap-3.5 rounded-[28px] rounded-ee-[90px] bg-surface p-6 sm:p-8"
      >
        <FormField id="teaser-name" label={t('home.teaser.name')}>
          <Input id="teaser-name" name="name" autoComplete="name" />
        </FormField>
        <FormField id="teaser-phone" label={t('home.teaser.phone')}>
          <Input id="teaser-phone" name="phone" type="tel" autoComplete="tel" dir="ltr" />
        </FormField>
        <FormField id="teaser-package" label={t('home.teaser.package')}>
          <Select id="teaser-package" name="package" defaultValue="">
            <option value="">{t('home.teaser.packageAny')}</option>
            {packages.map((pkg) => (
              <option key={pkg.id} value={pkg.id}>
                {pkg.name}
              </option>
            ))}
          </Select>
        </FormField>
        <Button type="submit" variant="primary" className="mt-1.5">
          {t('home.teaser.submit')}
        </Button>
      </form>
    </section>
  );
}

function HeroSkeleton() {
  return (
    <section className="container-content grid min-h-[620px] items-center gap-12 py-10 lg:grid-cols-2">
      <div className="flex flex-col gap-5">
        <Skeleton className="h-4 w-48" />
        <Skeleton className="h-24 w-full max-w-md" />
        <Skeleton className="h-12 w-full max-w-sm" />
      </div>
      <div className="grid grid-cols-2 gap-[18px]">
        <Skeleton className="aspect-[3/4] rounded-[28px] rounded-ss-[120px]" />
        <Skeleton className="mt-14 aspect-[3/4] rounded-[28px] rounded-ee-[120px]" />
      </div>
    </section>
  );
}

function CardsSkeleton({ count }: { count: number }) {
  return (
    <section className="container-content grid grid-cols-2 gap-[18px] py-14 lg:grid-cols-5">
      {Array.from({ length: count }, (_, index) => (
        <Skeleton key={index} className="aspect-[4/5] rounded-[24px]" />
      ))}
    </section>
  );
}
