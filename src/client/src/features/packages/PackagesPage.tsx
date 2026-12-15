import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';

import { PackagesBackground } from '@/components/common/Backgrounds';
import { DancingHeading } from '@/components/common/DancingHeading';
import { Eyebrow } from '@/components/common/Eyebrow';
import { QueryBoundary } from '@/components/common/QueryBoundary';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import { useFaq } from '@/hooks/useFaq';
import { useLanguage, useLocalizedPath } from '@/hooks/useLanguage';
import { usePackages } from '@/hooks/usePackages';
import { usePageTitle } from '@/hooks/usePageTitle';
import { cn } from '@/lib/cn';
import { formatPrice } from '@/lib/format';
import type { PackageDto } from '@/types/api';

/** Screen 4 (docs/design/screens/04-packages.html): three cards, the middle one highlighted, three mini FAQs. */
export function PackagesPage() {
  const { t } = useTranslation();
  usePageTitle(t('nav.packages'));

  return (
    <section className="relative overflow-hidden pt-14 pb-[72px]">
      <PackagesBackground />
      <div className="container-content relative flex flex-col gap-10">
        <div className="flex max-w-[640px] flex-col gap-3">
          <Eyebrow>{t('packages.eyebrow')}</Eyebrow>
          <DancingHeading text={t('packages.title')} className="display-1 lg:text-[80px]" />
          <p className="lead m-0">{t('packages.lead')}</p>
        </div>

        <QueryBoundary fallback={<PackagesSkeleton />}>
          <PackageCards />
        </QueryBoundary>

        <QueryBoundary fallback={null} errorFallback={() => null}>
          <MiniFaq />
        </QueryBoundary>
      </div>
    </section>
  );
}

// Card corners: the first card's 90 px corner sits at the bottom start, the last card's at the bottom end.
const cardCorners = [
  'rounded-[28px] rounded-ee-[90px]',
  'rounded-[28px]',
  'rounded-[28px] rounded-es-[90px]',
] as const;

function PackageCards() {
  const { data: packages } = usePackages();

  return (
    <div className="grid items-stretch gap-[22px] lg:grid-cols-3">
      {packages.map((pkg, index) => (
        <PackageCard
          key={pkg.id}
          pkg={pkg}
          cornerClassName={cardCorners[index % cardCorners.length] ?? cardCorners[1]}
        />
      ))}
    </div>
  );
}

function PackageCard({ pkg, cornerClassName }: { pkg: PackageDto; cornerClassName: string }) {
  const { t } = useTranslation();
  const language = useLanguage();
  const localized = useLocalizedPath();
  const highlighted = pkg.isHighlighted;

  return (
    <article
      className={cn(
        'relative flex flex-col gap-4 p-7 sm:p-8',
        highlighted
          ? 'rounded-[28px] bg-ink text-ground'
          : cn('bg-surface text-ink', cornerClassName),
      )}
    >
      {highlighted && (
        <span className="absolute start-7 -top-3.5 rounded-full bg-butter px-3.5 py-1.5 text-[13px] font-semibold text-ink">
          {t('packages.popular')}
        </span>
      )}

      <p className={cn('eyebrow m-0', highlighted && 'text-sage')}>
        {t('packages.duration', { count: pkg.durationMinutes })}
        {pkg.isSample ? ` · ${t('packages.sample')}` : ''}
      </p>
      <h2 className="m-0 font-display text-[36px] leading-none font-medium sm:text-[44px]">
        {pkg.name}
      </h2>
      <p className="m-0 font-display text-[44px] leading-none font-medium sm:text-[52px]">
        {formatPrice(pkg.priceIls, language)}
      </p>
      {pkg.description && <p className="m-0 text-base font-light">{pkg.description}</p>}

      <div aria-hidden="true" className={cn('h-px', highlighted ? 'bg-ink-soft' : 'bg-line')} />

      <ul className="m-0 flex list-none flex-col gap-2.5 p-0 text-base leading-[1.5] font-light">
        {pkg.features.map((feature) => (
          <li key={feature.id}>{feature.text}</li>
        ))}
      </ul>

      <Button
        asChild
        variant={highlighted ? 'butter' : 'outline'}
        className="mt-auto min-h-[50px] text-base"
      >
        <Link to={{ pathname: localized('booking'), search: `?package=${pkg.id}` }}>
          {t('packages.choose', { name: pkg.name })}
        </Link>
      </Button>
    </article>
  );
}

function MiniFaq() {
  const { data: sections } = useFaq();
  const items = sections.flatMap((section) => section.items).slice(0, 3);

  if (items.length === 0) {
    return null;
  }

  return (
    <div className="grid gap-[22px] text-[15px] leading-[1.55] font-light sm:grid-cols-3">
      {items.map((item) => (
        <div key={item.id} className="flex flex-col gap-1.5">
          <p className="m-0 font-semibold">{item.question}</p>
          <p className="m-0">{item.answer}</p>
        </div>
      ))}
    </div>
  );
}

function PackagesSkeleton() {
  return (
    <div className="grid gap-[22px] lg:grid-cols-3">
      {Array.from({ length: 3 }, (_, index) => (
        <Skeleton key={index} className="min-h-[480px] rounded-[28px]" />
      ))}
    </div>
  );
}
