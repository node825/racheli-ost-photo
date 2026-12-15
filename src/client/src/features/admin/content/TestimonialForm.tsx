import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';

import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { DialogClose } from '@/components/ui/dialog';
import { fieldAria, FormField } from '@/components/ui/form-field';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { toast } from '@/components/ui/toaster';
import { useCreateTestimonial, useUpdateTestimonial } from '@/hooks/useAdminTestimonials';
import type { TestimonialDto } from '@/types/api';

import { applyServerFieldErrors, errorMessage, formErrorMessage } from './form-errors';
import { PublishedPhotoPicker } from './PublishedPhotoPicker';
import {
  emptyTestimonialForm,
  isTestimonialField,
  type TestimonialFormValues,
  testimonialSchema,
  toCreateTestimonialRequest,
  toTestimonialForm,
  toUpdateTestimonialRequest,
} from './testimonial.schema';

/** What the editor dialog is open for: a new testimonial, or changes to an existing one. */
export type TestimonialEditor = { mode: 'create' } | { mode: 'edit'; testimonial: TestimonialDto };

interface TestimonialFormProps {
  editor: TestimonialEditor;
  /** Called after a successful save; the owner closes the dialog. */
  onSaved: () => void;
}

/** Field ids are prefixed so they stay unique next to the FAQ and settings forms. */
const fieldId = (name: keyof TestimonialFormValues) => `testimonial-${name}`;

/**
 * Author, both texts, an optional portrait from the published photos, and either "publish right away"
 * (create) or the position in the list (update), following the two request types. Create and update go
 * through their own hooks; server field errors land on the same fields the schema validates.
 */
export function TestimonialForm({ editor, onSaved }: TestimonialFormProps) {
  const { t } = useTranslation();
  const create = useCreateTestimonial();
  const update = useUpdateTestimonial();
  const pending = create.isPending || update.isPending;
  const [formError, setFormError] = useState<string | null>(null);

  const { register, handleSubmit, control, setError, formState } = useForm<TestimonialFormValues>({
    resolver: zodResolver(testimonialSchema),
    defaultValues:
      editor.mode === 'edit' ? toTestimonialForm(editor.testimonial) : emptyTestimonialForm,
  });

  const errorText = (field: keyof TestimonialFormValues) =>
    errorMessage(t, formState.errors[field]?.message);

  async function onSubmit(values: TestimonialFormValues) {
    setFormError(null);

    try {
      if (editor.mode === 'edit') {
        await update.mutateAsync({
          id: editor.testimonial.id,
          body: toUpdateTestimonialRequest(values),
        });
        toast.success(t('admin.content.testimonials.updated'));
      } else {
        await create.mutateAsync(toCreateTestimonialRequest(values));
        toast.success(t('admin.content.testimonials.created'));
      }

      onSaved();
    } catch (error) {
      if (!applyServerFieldErrors(error, isTestimonialField, setError)) {
        setFormError(formErrorMessage(t, error));
      }
    }
  }

  return (
    <form
      onSubmit={(event) => void handleSubmit(onSubmit)(event)}
      noValidate
      className="flex flex-col gap-4"
    >
      <FormField
        id={fieldId('authorName')}
        label={t('admin.content.testimonials.authorName')}
        error={errorText('authorName')}
      >
        <Input
          {...register('authorName')}
          {...fieldAria(fieldId('authorName'), errorText('authorName'))}
          autoComplete="off"
          disabled={pending}
        />
      </FormField>

      <FormField
        id={fieldId('textHe')}
        label={t('admin.content.testimonials.textHe')}
        error={errorText('textHe')}
      >
        <Textarea
          {...register('textHe')}
          {...fieldAria(fieldId('textHe'), errorText('textHe'))}
          rows={3}
          disabled={pending}
        />
      </FormField>

      <FormField
        id={fieldId('textEn')}
        label={t('admin.content.testimonials.textEn')}
        error={errorText('textEn')}
      >
        <Textarea
          {...register('textEn')}
          {...fieldAria(fieldId('textEn'), errorText('textEn'))}
          rows={3}
          dir="ltr"
          disabled={pending}
        />
      </FormField>

      <Controller
        control={control}
        name="photoId"
        render={({ field }) => (
          <div className="flex flex-col gap-2">
            <div className="flex min-h-11 flex-wrap items-center justify-between gap-3">
              <span className="text-sm font-semibold text-ink">
                {t('admin.content.testimonials.photo')}
              </span>
              {field.value !== '' && (
                <Button
                  variant="ghost"
                  size="sm"
                  onClick={() => field.onChange('')}
                  disabled={pending}
                >
                  {t('admin.content.testimonials.clearPhoto')}
                </Button>
              )}
            </div>
            <div className="max-h-[240px] overflow-y-auto p-0.5">
              <PublishedPhotoPicker
                value={field.value === '' ? [] : [field.value]}
                onChange={(ids) => field.onChange(ids[0] ?? '')}
                max={1}
                label={t('admin.content.testimonials.photo')}
                disabled={pending}
              />
            </div>
            {errorText('photoId') && (
              <p role="alert" className="m-0 text-[13px] font-semibold text-accent">
                {errorText('photoId')}
              </p>
            )}
          </div>
        )}
      />

      {editor.mode === 'create' ? (
        <div className="flex min-h-11 items-center gap-2">
          <Controller
            control={control}
            name="isPublished"
            render={({ field }) => (
              <Checkbox
                id={fieldId('isPublished')}
                checked={field.value}
                onCheckedChange={(checked) => field.onChange(checked === true)}
                onBlur={field.onBlur}
                disabled={pending}
              />
            )}
          />
          <Label htmlFor={fieldId('isPublished')} className="cursor-pointer text-[15px] font-light">
            {t('admin.content.testimonials.publishNow')}
          </Label>
        </div>
      ) : (
        <FormField
          id={fieldId('sortOrder')}
          label={t('admin.content.testimonials.sortOrder')}
          error={errorText('sortOrder')}
          className="max-w-[160px]"
        >
          <Input
            {...register('sortOrder')}
            {...fieldAria(fieldId('sortOrder'), errorText('sortOrder'))}
            type="number"
            inputMode="numeric"
            min={0}
            dir="ltr"
            disabled={pending}
          />
        </FormField>
      )}

      {formError && (
        <p role="alert" className="m-0 text-sm font-semibold text-accent">
          {formError}
        </p>
      )}

      <div className="flex flex-wrap justify-end gap-3">
        <DialogClose asChild>
          <Button variant="outline" size="sm">
            {t('admin.common.cancel')}
          </Button>
        </DialogClose>
        <Button type="submit" variant="primary" size="sm" disabled={pending}>
          {t('admin.common.save')}
        </Button>
      </div>
    </form>
  );
}
