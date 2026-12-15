import { zodResolver } from '@hookform/resolvers/zod';
import { useState, type ReactNode } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';

import { Button } from '@/components/ui/button';
import { fieldAria, FormField } from '@/components/ui/form-field';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import { toast } from '@/components/ui/toaster';
import { useAdminSiteSettings, useUpdateSiteSettings } from '@/hooks/useAdminSiteSettings';
import { isApiError } from '@/lib/api-error';

import { BackgroundPicker } from './BackgroundPicker';
import { applyServerFieldErrors, errorMessage, formErrorMessage } from './form-errors';
import { HeroPicker } from './HeroPicker';
import {
  isSiteSettingsField,
  type SiteSettingsFormValues,
  siteSettingsSchema,
  toSiteSettingsForm,
  toUpdateSiteSettingsRequest,
} from './site-settings.schema';

type TextFieldName = Exclude<keyof SiteSettingsFormValues, 'heroPhotoIds' | 'backgroundPhotoId'>;

interface TextFieldOptions {
  /** English and contact fields read left to right whatever the UI language. */
  ltr?: boolean;
  type?: 'text' | 'tel' | 'email';
  inputMode?: 'tel' | 'email' | 'numeric';
  multiline?: boolean;
  hint?: string;
  className?: string;
}

/**
 * The Site settings tab (docs/design/screens/13-admin-content.html): one form over every setting, grouped
 * as in the reference, with the hero and background photo pickers at the end. Saving replaces all settings at once; the
 * public pages re-read them on their next render.
 */
export function SiteSettingsTab() {
  const { t } = useTranslation();
  const { data: settings } = useAdminSiteSettings();
  const update = useUpdateSiteSettings();
  const [formError, setFormError] = useState<string | null>(null);

  const { register, handleSubmit, control, setError, reset, formState } =
    useForm<SiteSettingsFormValues>({
      resolver: zodResolver(siteSettingsSchema),
      defaultValues: toSiteSettingsForm(settings),
    });

  const errorText = (field: keyof SiteSettingsFormValues) =>
    errorMessage(t, formState.errors[field]?.message);

  async function onSubmit(values: SiteSettingsFormValues) {
    setFormError(null);

    try {
      const saved = await update.mutateAsync(toUpdateSiteSettingsRequest(values));
      // The saved values become the new baseline, so the form reads as clean again.
      reset(toSiteSettingsForm(saved));
      toast.success(t('admin.content.settings.saved'));
    } catch (error) {
      if (applyServerFieldErrors(error, isSiteSettingsField, setError)) {
        return;
      }

      // The hero rules are checked by the entity, not the validator, so they arrive as a bare code.
      if (isApiError(error) && error.errorCode.startsWith('settings.hero.')) {
        setError('heroPhotoIds', { type: 'server', message: error.errorCode });
        return;
      }

      if (isApiError(error) && error.errorCode.startsWith('settings.background.')) {
        setError('backgroundPhotoId', { type: 'server', message: error.errorCode });
        return;
      }

      setFormError(formErrorMessage(t, error));
    }
  }

  function textField(name: TextFieldName, options: TextFieldOptions = {}) {
    const error = errorText(name);
    const shared = {
      ...register(name),
      ...fieldAria(name, error, options.hint),
      dir: options.ltr ? ('ltr' as const) : undefined,
      disabled: update.isPending,
    };

    return (
      <FormField
        id={name}
        label={t(`admin.content.settings.${name}`)}
        error={error}
        hint={options.hint}
        className={options.className}
      >
        {options.multiline ? (
          <Textarea {...shared} rows={5} />
        ) : (
          <Input
            {...shared}
            type={options.type ?? 'text'}
            inputMode={options.inputMode}
            autoComplete="off"
          />
        )}
      </FormField>
    );
  }

  return (
    <form
      onSubmit={(event) => void handleSubmit(onSubmit)(event)}
      noValidate
      className="flex max-w-[960px] flex-col gap-8 rounded-[22px] rounded-ee-[70px] border border-line bg-surface p-6 sm:p-7"
    >
      <Group title={t('admin.content.settings.heading')}>
        {textField('photographerNameHe')}
        {textField('photographerNameEn', { ltr: true })}
        {textField('taglineHe', { className: 'sm:col-span-2' })}
        {textField('taglineEn', { ltr: true, className: 'sm:col-span-2' })}
      </Group>

      <Group title={t('admin.content.settings.contactHeading')}>
        {textField('phone', {
          ltr: true,
          type: 'tel',
          inputMode: 'tel',
          hint: t('admin.content.settings.phoneHint'),
        })}
        {textField('whatsAppNumber', {
          ltr: true,
          type: 'tel',
          inputMode: 'numeric',
          hint: t('admin.content.settings.whatsAppHint'),
        })}
        {textField('email', { ltr: true, type: 'email', inputMode: 'email' })}
        {textField('instagram', { ltr: true })}
        {textField('serviceAreaHe')}
        {textField('serviceAreaEn', { ltr: true })}
      </Group>

      <Group title={t('admin.content.settings.aboutHeading')}>
        {textField('aboutHe', { multiline: true, className: 'sm:col-span-2' })}
        {textField('aboutEn', { multiline: true, ltr: true, className: 'sm:col-span-2' })}
      </Group>

      <Controller
        control={control}
        name="heroPhotoIds"
        render={({ field }) => (
          <HeroPicker
            value={field.value}
            onChange={field.onChange}
            error={errorText('heroPhotoIds')}
            disabled={update.isPending}
          />
        )}
      />

      <Controller
        control={control}
        name="backgroundPhotoId"
        render={({ field }) => (
          <BackgroundPicker
            value={field.value}
            onChange={field.onChange}
            error={errorText('backgroundPhotoId')}
            disabled={update.isPending}
          />
        )}
      />

      {formError && (
        <p role="alert" className="m-0 text-sm font-semibold text-accent">
          {formError}
        </p>
      )}

      <div className="flex justify-end">
        <Button type="submit" variant="primary" size="sm" disabled={update.isPending}>
          {update.isPending ? t('admin.content.settings.saving') : t('admin.content.settings.save')}
        </Button>
      </div>
    </form>
  );
}

/** A titled group of fields: two columns from the small breakpoint, one on phones. */
function Group({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-4">
      <h2 className="m-0 font-display text-[24px] font-medium">{title}</h2>
      <div className="grid gap-4 sm:grid-cols-2">{children}</div>
    </section>
  );
}
