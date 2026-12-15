import { useQueryClient } from '@tanstack/react-query';
import { useState, type ChangeEvent, type FormEvent, type ReactNode } from 'react';
import { useTranslation } from 'react-i18next';

import { queryKeys } from '@/api/query-keys';
import { BookingStatusChip, isBookingStatus } from '@/components/common/BookingStatusChip';
import { Button } from '@/components/ui/button';
import { fieldAria, FormField } from '@/components/ui/form-field';
import { Select } from '@/components/ui/select';
import { Skeleton } from '@/components/ui/skeleton';
import { Textarea } from '@/components/ui/textarea';
import { toast } from '@/components/ui/toaster';
import {
  useAdminBooking,
  useChangeBookingStatus,
  useUpdateBookingNotes,
} from '@/hooks/useAdminBookings';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { formatDate, formatDateTime } from '@/lib/format';
import type { BookingRequestDto } from '@/types/api';

import { bookingErrorMessage } from './bookingErrors';

/** Mirrors `BookingRequest.AdminNotesMaxLength` on the server (UpdateBookingNotes validator). */
export const ADMIN_NOTES_MAX_LENGTH = 4000;

const PANEL_TITLE_ID = 'booking-detail-title';

const contactLinkClassName =
  'inline-flex min-h-[44px] items-center rounded-full border border-line bg-surface px-4 font-semibold transition-colors hover:text-accent';

interface BookingDetailPanelProps {
  id: string;
  onClose: () => void;
}

/**
 * The detail panel of the reference (docs/design/screens/12-admin-bookings.html): who asked, how to reach
 * them (phone, WhatsApp, email), what they asked for, their message, then the status change and the
 * internal notes. Reads with Suspense, so the page wraps it in a QueryBoundary.
 */
export function BookingDetailPanel({ id, onClose }: BookingDetailPanelProps) {
  const { t } = useTranslation();
  const language = useCurrentLanguage();
  const { data: booking } = useAdminBooking(id);

  const facts: Array<{ label: string; value: ReactNode }> = [
    {
      label: t('admin.bookings.detail.package'),
      value: booking.packageName ?? t('admin.bookings.detail.packageNone'),
    },
    {
      label: t('admin.bookings.detail.preferredDate'),
      value: booking.preferredDate
        ? formatDate(booking.preferredDate, language)
        : t('admin.bookings.detail.dateFlexible'),
    },
    { label: t('admin.bookings.detail.children'), value: childrenOf(booking, t) },
    {
      label: t('admin.bookings.detail.language'),
      value: t(`admin.bookings.language.${booking.language}`),
    },
  ];

  if (booking.contactedAt) {
    facts.push({
      label: t('admin.bookings.detail.contactedAt'),
      value: formatDateTime(booking.contactedAt, language),
    });
  }

  if (booking.scheduledAt) {
    facts.push({
      label: t('admin.bookings.detail.scheduledAt'),
      value: formatDateTime(booking.scheduledAt, language),
    });
  }

  return (
    <article
      aria-labelledby={PANEL_TITLE_ID}
      className="flex flex-col gap-5 rounded-[22px] rounded-ee-[70px] border border-line bg-ground p-6"
    >
      <header className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex min-w-0 flex-col gap-1">
          <p className="m-0 font-label text-[12px] tracking-[0.06em] text-ink-muted">
            {t('admin.bookings.detail.eyebrow', {
              reference: booking.referenceCode,
              date: formatDateTime(booking.createdAt, language),
            })}
          </p>
          <h2 id={PANEL_TITLE_ID} className="display-3 m-0 break-words">
            {booking.fullName}
          </h2>
        </div>
        <div className="flex items-center gap-2">
          <BookingStatusChip status={booking.status} className="px-3.5 py-1.5" />
          <Button variant="ghost" size="sm" className="px-3" onClick={onClose}>
            {t('common.close')}
          </Button>
        </div>
      </header>

      <div className="flex flex-wrap items-center gap-3">
        <a href={`tel:${booking.phone}`} dir="ltr" className={contactLinkClassName}>
          {booking.phone}
        </a>
        <Button asChild size="sm" className="text-[15px]">
          <a href={booking.whatsAppLink} target="_blank" rel="noopener noreferrer">
            {t('common.whatsappAria')}
          </a>
        </Button>
        {booking.email && (
          <a href={`mailto:${booking.email}`} dir="ltr" className={contactLinkClassName}>
            {booking.email}
          </a>
        )}
      </div>

      <dl className="m-0 grid grid-cols-2 gap-3 text-[15px]">
        {facts.map((fact) => (
          <div key={fact.label} className="flex flex-col gap-0.5">
            <dt className="text-[12px] text-ink-muted">{fact.label}</dt>
            <dd className="m-0 font-semibold">{fact.value}</dd>
          </div>
        ))}
      </dl>

      <section aria-label={t('admin.bookings.detail.message')} className="flex flex-col gap-1">
        <h3 className="m-0 text-[12px] font-normal text-ink-muted">
          {t('admin.bookings.detail.message')}
        </h3>
        {booking.message ? (
          <p className="m-0 rounded-input bg-surface px-3.5 py-3 leading-normal font-light whitespace-pre-line">
            {booking.message}
          </p>
        ) : (
          <p className="m-0 rounded-input bg-surface px-3.5 py-3 text-sm font-light text-ink-muted">
            {t('admin.bookings.detail.noMessage')}
          </p>
        )}
      </section>

      <StatusChange booking={booking} />
      <NotesForm key={booking.id} booking={booking} />
    </article>
  );
}

/** What stands in for the panel before a request is chosen. */
export function BookingDetailPlaceholder() {
  const { t } = useTranslation();

  return (
    <div className="flex min-h-[220px] items-center justify-center rounded-[22px] rounded-ee-[70px] border border-dashed border-line-strong p-6 text-center">
      <p className="m-0 max-w-xs text-[15px] text-ink-muted">
        {t('admin.bookings.detail.placeholder')}
      </p>
    </div>
  );
}

/** The shape of the panel while a request loads. */
export function BookingDetailSkeleton() {
  return (
    <div
      aria-busy="true"
      className="flex flex-col gap-5 rounded-[22px] rounded-ee-[70px] border border-line bg-ground p-6"
    >
      <Skeleton className="h-4 w-48 max-w-full" />
      <Skeleton className="h-9 w-64 max-w-full" />
      <div className="flex gap-3">
        <Skeleton className="h-11 w-36 rounded-full" />
        <Skeleton className="h-11 w-40 rounded-full" />
      </div>
      <Skeleton className="h-24 w-full rounded-input" />
      <Skeleton className="h-11 w-full rounded-input" />
      <Skeleton className="h-24 w-full rounded-input" />
    </div>
  );
}

function childrenOf(booking: BookingRequestDto, t: ReturnType<typeof useTranslation>['t']) {
  const { childrenCount, childrenAges } = booking;

  if (childrenCount !== null && childrenAges) {
    return t('admin.bookings.detail.childrenBoth', { number: childrenCount, ages: childrenAges });
  }

  if (childrenCount !== null) {
    return String(childrenCount);
  }

  return childrenAges ?? t('admin.bookings.detail.notGiven');
}

/**
 * A select with the current status and the moves the state machine allows from it. The change is sent
 * on selection; a refusal (409 `booking.invalid_transition`, when the request moved on in another tab)
 * shows the translated error and reloads the request so the select offers the right moves again.
 */
function StatusChange({ booking }: { booking: BookingRequestDto }) {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const changeStatus = useChangeBookingStatus();
  const [chosen, setChosen] = useState<BookingRequestDto['status'] | null>(null);
  const [error, setError] = useState<string | null>(null);

  const fieldId = 'booking-status';
  const options = [booking.status, ...booking.allowedTransitions];
  const isFinal = booking.allowedTransitions.length === 0;
  const hint = isFinal ? t('admin.bookings.statusChange.final') : undefined;

  function onChange(event: ChangeEvent<HTMLSelectElement>) {
    const next = event.target.value;

    if (!isBookingStatus(next) || next === booking.status) {
      return;
    }

    setChosen(next);
    setError(null);
    changeStatus.mutate(
      { id: booking.id, status: next },
      {
        onSuccess: () => {
          toast.success(
            t('admin.bookings.statusChange.success', {
              status: t(`admin.common.bookingStatus.${next}`),
            }),
          );
        },
        onError: (failure) => {
          setError(bookingErrorMessage(t, failure));
          void queryClient.invalidateQueries({ queryKey: queryKeys.admin.bookings.all });
        },
        onSettled: () => setChosen(null),
      },
    );
  }

  return (
    <FormField
      id={fieldId}
      label={t('admin.bookings.statusChange.label')}
      error={error ?? undefined}
      hint={hint}
    >
      <Select
        {...fieldAria(fieldId, error ?? undefined, hint)}
        value={chosen ?? booking.status}
        onChange={onChange}
        disabled={isFinal || changeStatus.isPending}
        className="bg-surface"
      >
        {options.map((status) => (
          <option key={status} value={status}>
            {t(`admin.common.bookingStatus.${status}`)}
          </option>
        ))}
      </Select>
    </FormField>
  );
}

/** Racheli's private notes on a request, saved explicitly; the parent never sees them. */
function NotesForm({ booking }: { booking: BookingRequestDto }) {
  const { t } = useTranslation();
  const updateNotes = useUpdateBookingNotes();
  const [value, setValue] = useState(booking.adminNotes ?? '');
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const fieldId = 'booking-notes';
  const isDirty = value !== (booking.adminNotes ?? '');
  const hint = t('admin.bookings.notes.hint', { max: ADMIN_NOTES_MAX_LENGTH });

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const adminNotes = value.trim();

    updateNotes.mutate(
      { id: booking.id, adminNotes: adminNotes || null },
      {
        onSuccess: () => {
          setValue(adminNotes);
          setSaved(true);
          setError(null);
        },
        onError: (failure) => {
          setSaved(false);
          setError(bookingErrorMessage(t, failure));
        },
      },
    );
  }

  return (
    <form onSubmit={onSubmit} className="flex flex-col gap-3">
      <FormField
        id={fieldId}
        label={t('admin.bookings.notes.label')}
        error={error ?? undefined}
        hint={hint}
      >
        <Textarea
          {...fieldAria(fieldId, error ?? undefined, hint)}
          value={value}
          rows={4}
          maxLength={ADMIN_NOTES_MAX_LENGTH}
          placeholder={t('admin.bookings.notes.placeholder')}
          className="bg-surface"
          onChange={(event) => {
            setValue(event.target.value);
            setSaved(false);
          }}
        />
      </FormField>
      <div className="flex flex-wrap items-center justify-end gap-3">
        {saved && (
          <p role="status" className="m-0 text-sm font-semibold text-sea">
            {t('admin.bookings.notes.saved')}
          </p>
        )}
        <Button type="submit" size="sm" disabled={!isDirty || updateNotes.isPending}>
          {updateNotes.isPending ? t('admin.bookings.notes.saving') : t('admin.common.save')}
        </Button>
      </div>
    </form>
  );
}
