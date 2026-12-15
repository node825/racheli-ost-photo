import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { FaqBackground } from '@/components/common/Backgrounds';
import { DancingHeading } from '@/components/common/DancingHeading';
import { Eyebrow } from '@/components/common/Eyebrow';
import { QueryBoundary } from '@/components/common/QueryBoundary';
import { whatsAppLink } from '@/components/common/WhatsAppButton';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import { useFaq } from '@/hooks/useFaq';
import { usePageTitle } from '@/hooks/usePageTitle';
import { useOptionalSiteSettings } from '@/hooks/useSiteSettings';
import { cn } from '@/lib/cn';
import type { FaqSection } from '@/types/api';

const sectionColor: Record<FaqSection, string> = {
  Before: 'text-accent',
  During: 'text-plum',
  After: 'text-sea',
};

/** Screen 6 (docs/design/screens/06-faq.html): section pills, accordions per section, a WhatsApp card. */
export function FaqPage() {
  const { t } = useTranslation();
  usePageTitle(t('nav.faq'));

  return (
    <>
      <section className="relative overflow-hidden pt-12 pb-6">
        <FaqBackground />
        <div className="container-content relative flex flex-col gap-3">
          <Eyebrow>{t('faq.eyebrow')}</Eyebrow>
          <DancingHeading
            text={t('faq.title')}
            letterColors={['apricot']}
            className="display-1 lg:text-[80px]"
          />
        </div>
      </section>

      <QueryBoundary fallback={<FaqSkeleton />}>
        <FaqContent />
      </QueryBoundary>
    </>
  );
}

function FaqContent() {
  const { t } = useTranslation();
  const { data: sections } = useFaq();
  const settings = useOptionalSiteSettings();
  const [active, setActive] = useState<FaqSection | undefined>(sections[0]?.section);

  return (
    <section className="container-content grid items-start gap-10 pt-6 pb-[72px] lg:grid-cols-[1fr_2fr] lg:gap-14">
      <nav aria-label={t('faq.eyebrow')} className="flex flex-col gap-2.5 font-label text-base">
        {sections.map((section) => (
          <a
            key={section.section}
            href={`#${section.section.toLowerCase()}`}
            onClick={() => setActive(section.section)}
            className={cn(
              'rounded-full px-[18px] py-3.5 transition-colors',
              active === section.section ? 'bg-ink text-ground' : 'bg-surface hover:text-accent',
            )}
          >
            {t(`faq.sections.${section.section}`)}
          </a>
        ))}

        <div className="mt-5 flex flex-col gap-2 rounded-[28px] rounded-ee-[70px] bg-[linear-gradient(160deg,#F6DC8C,#F7C5A2)] p-5 font-body">
          <h2 className="m-0 font-display text-[26px] font-medium">{t('faq.noAnswerTitle')}</h2>
          <p className="m-0 text-[15px] font-light">{t('faq.noAnswerText')}</p>
          {settings?.whatsAppNumber && (
            <Button asChild variant="dark" size="sm" className="mt-1.5 min-h-[46px] text-[15px]">
              <a
                href={whatsAppLink(settings.whatsAppNumber)}
                target="_blank"
                rel="noopener noreferrer"
              >
                {t('faq.noAnswerButton')}
              </a>
            </Button>
          )}
        </div>
      </nav>

      <div className="flex flex-col gap-9">
        {sections.map((section, sectionIndex) => (
          <div
            key={section.section}
            id={section.section.toLowerCase()}
            className="flex flex-col gap-3"
          >
            <h2
              className={cn(
                'm-0 mb-1.5 font-display text-[36px] font-medium',
                sectionColor[section.section],
              )}
            >
              {t(`faq.sections.${section.section}`)}
            </h2>
            {section.items.map((item, itemIndex) => (
              <details
                key={item.id}
                open={sectionIndex === 0 && itemIndex === 0}
                className="group rounded-[22px] bg-surface px-6 py-4"
              >
                <summary className="flex cursor-pointer items-center justify-between gap-4 text-[19px] font-semibold">
                  {item.question}
                  <span
                    aria-hidden="true"
                    className="text-accent transition-transform group-open:rotate-45"
                  >
                    +
                  </span>
                </summary>
                <p className="m-0 mt-2.5 text-[17px] leading-[1.6] font-light">{item.answer}</p>
              </details>
            ))}
          </div>
        ))}
      </div>
    </section>
  );
}

function FaqSkeleton() {
  return (
    <section className="container-content grid gap-10 pt-6 pb-[72px] lg:grid-cols-[1fr_2fr]">
      <div className="flex flex-col gap-2.5">
        <Skeleton className="h-12 rounded-full" />
        <Skeleton className="h-12 rounded-full" />
        <Skeleton className="h-12 rounded-full" />
      </div>
      <div className="flex flex-col gap-3">
        {Array.from({ length: 5 }, (_, index) => (
          <Skeleton key={index} className="h-16 rounded-[22px]" />
        ))}
      </div>
    </section>
  );
}
