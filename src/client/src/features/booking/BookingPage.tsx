import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router';

import { BookingBackground } from '@/components/common/Backgrounds';
import { DancingHeading } from '@/components/common/DancingHeading';
import { Eyebrow } from '@/components/common/Eyebrow';
import { QueryBoundary } from '@/components/common/QueryBoundary';
import { whatsAppLink } from '@/components/common/WhatsAppButton';
import { Button } from '@/components/ui/button';
import { fieldAria, FormField } from '@/components/ui/form-field';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { Skeleton } from '@/components/ui/skeleton';
import { Textarea } from '@/components/ui/textarea';
import { toast } from '@/components/ui/toaster';
import { useCreateBookingRequest } from '@/hooks/useBookingRequests';
import { useLanguage, useLocalizedPath } from '@/hooks/useLanguage';
import { useOnlineStatus } from '@/hooks/useOnlineStatus';
import { usePackages } from '@/hooks/usePackages';
import { usePageTitle } from '@/hooks/usePageTitle';
import { useOptionalSiteSettings } from '@/hooks/useSiteSettings';
import { isApiError } from '@/lib/api-error';
import { todayIsoDate } from '@/lib/format';
import {
  bookingRequestSchema,
  emptyBookingForm,
  toBookingCommand,
  type BookingFormValues,
} from '@/schemas/booking-request.schema';

const stepColors = ['bg-butter', 'bg-blossom', 'bg-sky'] as const;

/** Screen 7 (docs/design/screens/07-booking.html): explainer, form, thank-you state with the reference code. */
export function BookingPage() {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  const settings = useOptionalSiteSettings();
  const [referenceCode, setReferenceCode] = useState<string | null>(null);
  usePageTitle(t('nav.booking'));

  return (
    <section className="relative overflow-hidden pt-12 pb-[72px]">
      <BookingBackground />
      <div className="container-content relative flex flex-col gap-10">
        {referenceCode ? (
          <ThankYou referenceCode={referenceCode} />
        ) : (
          <div className="grid items-start gap-10 lg:grid-cols-[1fr_1.2fr] lg:gap-14">
            <div className="flex flex-col gap-5 lg:pt-6">
              <Eyebrow>{t('booking.eyebrow')}</Eyebrow>
              <DancingHeading
                text={t('booking.title')}
                letterColors={['apricot']}
                className="display-1 lg:text-[76px]"
              />
              <p className="m-0 max-w-[460px] text-[20px] leading-[1.65] font-light">
                {t('booking.lead')}
              </p>

              <ol className="m-0 mt-2 flex list-none flex-col gap-3.5 p-0">
                {stepColors.map((color, index) => (
                  <li key={color} className="flex items-center gap-3.5">
                    <span
                      aria-hidden="true"
                      className={`flex size-11 shrink-0 items-center justify-center rounded-full font-display text-[20px] font-medium ${color}`}
                    >
                      {index + 1}
                    </span>
                    <span className="text-[17px] font-light">
                      {t(`booking.steps.${index + 1}`)}
                    </span>
                  </li>
                ))}
              </ol>

              {settings?.whatsAppNumber && (
                <Button
                  asChild
                  variant="outline"
                  className="mt-2.5 min-h-[50px] self-start text-base"
                >
                  <a
                    href={whatsAppLink(settings.whatsAppNumber)}
                    target="_blank"
                    rel="noopener noreferrer"
                  >
                    {t('booking.orWhatsapp')}
                  </a>
                </Button>
              )}
            </div>

            <QueryBoundary
              fallback={<Skeleton className="min-h-[560px] rounded-[28px] rounded-ee-[100px]" />}
            >
              <BookingForm onCreated={setReferenceCode} />
            </QueryBoundary>
          </div>
        )}

        {referenceCode && (
          <Button asChild variant="outline" className="self-start">
            <Link to={localized('gallery')}>{t('common.toGallery')}</Link>
          </Button>
        )}
      </div>
    </section>
  );
}

function BookingForm({ onCreated }: { onCreated: (referenceCode: string) => void }) {
  const { t } = useTranslation();
  const language = useLanguage();
  const online = useOnlineStatus();
  const [searchParams] = useSearchParams();
  const { data: packages } = usePackages();
  const createBooking = useCreateBookingRequest();

  const form = useForm<BookingFormValues>({
    resolver: zodResolver(bookingRequestSchema),
    defaultValues: {
      ...emptyBookingForm,
      fullName: searchParams.get('name') ?? '',
      phone: searchParams.get('phone') ?? '',
      packageId: packages.some((pkg) => pkg.id === searchParams.get('package'))
        ? (searchParams.get('package') ?? '')
        : '',
    },
  });

  const { register, handleSubmit, setError, formState } = form;
  const errorText = (field: keyof BookingFormValues) => {
    const code = formState.errors[field]?.message;
    return code ? t(`errors.${code}`, { defaultValue: t('errors.validation.invalid') }) : undefined;
  };

  async function onSubmit(values: BookingFormValues) {
    try {
      const created = await createBooking.mutateAsync(toBookingCommand(values, language));
      onCreated(created.referenceCode);
    } catch (error) {
      if (isApiError(error) && error.isValidation) {
        // Server field errors land on the same fields the client validates.
        for (const [field, codes] of Object.entries(error.fieldErrors)) {
          if (field in emptyBookingForm && codes[0]) {
            setError(field as keyof BookingFormValues, { type: 'server', message: codes[0] });
          }
        }
        return;
      }

      const code = isApiError(error) ? error.errorCode : 'unknown';
      toast.error(t(`errors.${code}`, { defaultValue: t('booking.submitFailed') }));
    }
  }

  const submitting = createBooking.isPending;

  return (
    <form
      onSubmit={(event) => void handleSubmit(onSubmit)(event)}
      noValidate
      className="grid gap-4 rounded-[28px] rounded-ee-[100px] bg-surface p-6 sm:grid-cols-2 sm:p-9"
    >
      <FormField id="fullName" label={t('booking.fields.fullName')} error={errorText('fullName')}>
        <Input
          {...register('fullName')}
          {...fieldAria('fullName', errorText('fullName'))}
          autoComplete="name"
        />
      </FormField>

      <FormField id="phone" label={t('booking.fields.phone')} error={errorText('phone')}>
        <Input
          {...register('phone')}
          {...fieldAria('phone', errorText('phone'))}
          type="tel"
          inputMode="tel"
          dir="ltr"
          autoComplete="tel"
          placeholder={t('booking.fields.phonePlaceholder')}
        />
      </FormField>

      <FormField
        id="email"
        label={t('booking.fields.email')}
        error={errorText('email')}
        className="sm:col-span-2"
      >
        <Input
          {...register('email')}
          {...fieldAria('email', errorText('email'))}
          type="email"
          dir="ltr"
          autoComplete="email"
        />
      </FormField>

      <FormField id="packageId" label={t('booking.fields.package')} error={errorText('packageId')}>
        <Select {...register('packageId')} {...fieldAria('packageId', errorText('packageId'))}>
          <option value="">{t('booking.fields.packageAny')}</option>
          {packages.map((pkg) => (
            <option key={pkg.id} value={pkg.id}>
              {pkg.name}
            </option>
          ))}
        </Select>
      </FormField>

      <FormField
        id="preferredDate"
        label={t('booking.fields.preferredDate')}
        error={errorText('preferredDate')}
      >
        <Input
          {...register('preferredDate')}
          {...fieldAria('preferredDate', errorText('preferredDate'))}
          type="date"
          min={todayIsoDate()}
        />
      </FormField>

      <FormField
        id="childrenCount"
        label={t('booking.fields.childrenCount')}
        error={errorText('childrenCount')}
      >
        <Input
          {...register('childrenCount')}
          {...fieldAria('childrenCount', errorText('childrenCount'))}
          type="number"
          inputMode="numeric"
          min={1}
          max={20}
        />
      </FormField>

      <FormField
        id="childrenAges"
        label={t('booking.fields.childrenAges')}
        error={errorText('childrenAges')}
      >
        <Input
          {...register('childrenAges')}
          {...fieldAria('childrenAges', errorText('childrenAges'))}
          placeholder={t('booking.fields.childrenAgesPlaceholder')}
        />
      </FormField>

      <FormField
        id="message"
        label={t('booking.fields.message')}
        error={errorText('message')}
        className="sm:col-span-2"
      >
        <Textarea
          {...register('message')}
          {...fieldAria('message', errorText('message'))}
          rows={3}
        />
      </FormField>

      <p className="m-0 text-[13px] font-light text-ink-muted sm:col-span-2">
        {t('booking.privacy')}
      </p>

      <Button
        type="submit"
        variant="primary"
        disabled={submitting || !online}
        className="min-h-[54px] sm:col-span-2"
      >
        {submitting ? t('booking.submitting') : t('booking.submit')}
      </Button>
    </form>
  );
}

function ThankYou({ referenceCode }: { referenceCode: string }) {
  const { t } = useTranslation();
  const localized = useLocalizedPath();

  return (
    <div
      role="status"
      className="grid items-center gap-6 rounded-[28px] rounded-ss-[100px] bg-[linear-gradient(135deg,#F6DC8C,#F7C5A2)] p-8 sm:grid-cols-[1fr_auto] sm:p-10"
    >
      <div className="flex flex-col gap-2.5">
        <DancingHeading
          as="h1"
          text={t('booking.thanksTitle')}
          letterColors={['accent']}
          className="display-2 lg:text-[44px]"
        />
        <p className="m-0 text-body font-light">
          {t('booking.thanksText', { reference: referenceCode })}
        </p>
      </div>
      <Button asChild variant="dark" className="min-h-[50px] text-base">
        <Link to={localized('gallery')}>{t('booking.thanksGallery')}</Link>
      </Button>
    </div>
  );
}
