import { useTranslation } from 'react-i18next';

import { AboutBackground } from '@/components/common/Backgrounds';
import { DancingHeading } from '@/components/common/DancingHeading';
import { Eyebrow } from '@/components/common/Eyebrow';
import { PhotoImage } from '@/components/common/PhotoGrid';
import { PhotoPlaceholder } from '@/components/common/PhotoPlaceholder';
import { QueryBoundary } from '@/components/common/QueryBoundary';
import { FlowerVector } from '@/components/common/Vectors';
import { Skeleton } from '@/components/ui/skeleton';
import { useCategories } from '@/hooks/useCategories';
import { usePageTitle } from '@/hooks/usePageTitle';
import { usePhotos } from '@/hooks/usePhotos';
import { useSiteSettings } from '@/hooks/useSiteSettings';
import { useTestimonials } from '@/hooks/useTestimonials';
import { cn } from '@/lib/cn';
import { splitParagraphs } from '@/lib/format';

const BEHIND_THE_SCENES_SLUG = 'behind-the-scenes';

/** Screen 5 (docs/design/screens/05-about.html): portrait, three paragraphs, three stat cards, behind the scenes. */
export function AboutPage() {
  const { t } = useTranslation();
  usePageTitle(t('nav.about'));

  return (
    <>
      <QueryBoundary fallback={<AboutSkeleton />}>
        <AboutIntro />
        <AboutStats />
      </QueryBoundary>
      <section className="container-content flex flex-col gap-5 pt-4 pb-[72px]">
        <h2 className="display-2 m-0">{t('about.behindTitle')}</h2>
        <QueryBoundary
          fallback={<BehindTheScenesPlaceholders />}
          errorFallback={() => <BehindTheScenesPlaceholders />}
        >
          <BehindTheScenes />
        </QueryBoundary>
      </section>
    </>
  );
}

function AboutIntro() {
  const { t } = useTranslation();
  const { data: settings } = useSiteSettings();
  const [first, ...rest] = settings.photographerName;
  const paragraphs = splitParagraphs(settings.about);

  return (
    <section className="relative overflow-hidden pt-14 pb-16">
      <AboutBackground />
      <div className="container-content relative grid items-center gap-12 lg:grid-cols-[1fr_1.3fr] lg:gap-16">
        <div className="relative mx-auto w-full max-w-[420px] lg:max-w-none">
          <PhotoPlaceholder
            index={4}
            angle={150}
            className="aspect-[4/5] rounded-[50%] rounded-ee-[18%]"
            role="img"
            aria-hidden={undefined}
            aria-label={t('about.portraitPlaceholder')}
          />
          <FlowerVector className="absolute -end-6 -top-7 size-[100px]" />
        </div>
        <div className="flex flex-col gap-5">
          <Eyebrow>{t('about.eyebrow')}</Eyebrow>
          <DancingHeading
            text={t('about.title', { first: first ?? '', rest: rest.join('') })}
            className="display-1 lg:text-[76px]"
          />
          {paragraphs.map((paragraph) => (
            <p key={paragraph} className="m-0 text-[20px] leading-[1.65] font-light">
              {paragraph}
            </p>
          ))}
        </div>
      </div>
    </section>
  );
}

function AboutStats() {
  const { t } = useTranslation();
  const { data: categories } = useCategories();
  const { data: testimonials } = useTestimonials();
  const publishedPhotos = categories.reduce(
    (sum, category) => sum + category.publishedPhotoCount,
    0,
  );

  const stats = [
    {
      value: publishedPhotos,
      label: t('about.statPhotos'),
      color: 'text-accent',
      corner: 'rounded-ee-[80px]',
    },
    {
      value: categories.length,
      label: t('about.statCategories'),
      color: 'text-plum',
      corner: 'rounded-se-[80px]',
    },
    {
      value: testimonials.length,
      label: t('about.statTestimonials'),
      color: 'text-sea',
      corner: 'rounded-ss-[80px]',
    },
  ];

  return (
    <section className="container-content grid gap-[22px] py-14 sm:grid-cols-3">
      {stats.map((stat) => (
        <div
          key={stat.label}
          className={cn('flex flex-col gap-2.5 rounded-[28px] bg-surface p-7', stat.corner)}
        >
          <p className={cn('m-0 font-display text-[52px] leading-none font-medium', stat.color)}>
            {stat.value}
          </p>
          <p className="m-0 text-base font-light">{stat.label}</p>
        </div>
      ))}
    </section>
  );
}

function BehindTheScenes() {
  const { data } = usePhotos(BEHIND_THE_SCENES_SLUG);
  const photos = data.pages.flatMap((page) => page.items).slice(0, 4);

  if (photos.length === 0) {
    return <BehindTheScenesPlaceholders />;
  }

  return (
    <div className="grid grid-cols-2 gap-3.5 lg:grid-cols-4">
      {photos.map((photo) => (
        <div key={photo.id} className="aspect-square overflow-hidden rounded-[18px]">
          <PhotoImage
            photo={photo}
            sizes="(min-width: 1024px) 25vw, 50vw"
            className="h-full rounded-none"
            imageClassName="h-full"
          />
        </div>
      ))}
    </div>
  );
}

function BehindTheScenesPlaceholders() {
  return (
    <div className="grid grid-cols-2 gap-3.5 lg:grid-cols-4">
      {[4, 3, 2, 1].map((index) => (
        <PhotoPlaceholder key={index} index={index} className="aspect-square" />
      ))}
    </div>
  );
}

function AboutSkeleton() {
  return (
    <section className="container-content grid items-center gap-12 py-14 lg:grid-cols-[1fr_1.3fr]">
      <Skeleton className="aspect-[4/5] rounded-[50%] rounded-ee-[18%]" />
      <div className="flex flex-col gap-5">
        <Skeleton className="h-4 w-24" />
        <Skeleton className="h-20 w-full max-w-md" />
        <Skeleton className="h-28 w-full" />
      </div>
    </section>
  );
}
