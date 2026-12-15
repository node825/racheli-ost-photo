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
import { Select } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import { toast } from '@/components/ui/toaster';
import { useCreateFaqItem, useUpdateFaqItem } from '@/hooks/useAdminFaq';
import type { FaqItemDto, FaqSection } from '@/types/api';

import {
  emptyFaqItemForm,
  FAQ_SECTIONS,
  type FaqItemFormValues,
  faqItemSchema,
  isFaqItemField,
  toFaqItemForm,
  toFaqItemRequest,
} from './faq-item.schema';
import { applyServerFieldErrors, errorMessage, formErrorMessage } from './form-errors';

/** What the editor dialog is open for: a new question in a section, or changes to an existing one. */
export type FaqEditor =
  { mode: 'create'; section: FaqSection } | { mode: 'edit'; item: FaqItemDto };

interface FaqItemFormProps {
  editor: FaqEditor;
  /** Called after a successful save; the owner closes the dialog. */
  onSaved: () => void;
}

/** Field ids are prefixed so they stay unique next to the testimonial and settings forms. */
const fieldId = (name: keyof FaqItemFormValues) => `faq-${name}`;

/**
 * Section, question and answer in both languages, and whether the item shows on the site: the one body
 * the create and update endpoints share. Server field errors land on the same fields the schema validates.
 */
export function FaqItemForm({ editor, onSaved }: FaqItemFormProps) {
  const { t } = useTranslation();
  const create = useCreateFaqItem();
  const update = useUpdateFaqItem();
  const pending = create.isPending || update.isPending;
  const [formError, setFormError] = useState<string | null>(null);

  const { register, handleSubmit, control, setError, formState } = useForm<FaqItemFormValues>({
    resolver: zodResolver(faqItemSchema),
    defaultValues:
      editor.mode === 'edit' ? toFaqItemForm(editor.item) : emptyFaqItemForm(editor.section),
  });

  const errorText = (field: keyof FaqItemFormValues) =>
    errorMessage(t, formState.errors[field]?.message);

  async function onSubmit(values: FaqItemFormValues) {
    setFormError(null);

    try {
      if (editor.mode === 'edit') {
        await update.mutateAsync({ id: editor.item.id, body: toFaqItemRequest(values) });
        toast.success(t('admin.content.faq.updated'));
      } else {
        await create.mutateAsync(toFaqItemRequest(values));
        toast.success(t('admin.content.faq.created'));
      }

      onSaved();
    } catch (error) {
      if (!applyServerFieldErrors(error, isFaqItemField, setError)) {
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
        id={fieldId('section')}
        label={t('admin.content.faq.section')}
        error={errorText('section')}
        className="max-w-[280px]"
      >
        <Select
          {...register('section')}
          {...fieldAria(fieldId('section'), errorText('section'))}
          disabled={pending}
        >
          {FAQ_SECTIONS.map((section) => (
            <option key={section} value={section}>
              {t(`faq.sections.${section}`)}
            </option>
          ))}
        </Select>
      </FormField>

      <div className="grid gap-4 sm:grid-cols-2">
        <FormField
          id={fieldId('questionHe')}
          label={t('admin.content.faq.questionHe')}
          error={errorText('questionHe')}
        >
          <Input
            {...register('questionHe')}
            {...fieldAria(fieldId('questionHe'), errorText('questionHe'))}
            autoComplete="off"
            disabled={pending}
          />
        </FormField>
        <FormField
          id={fieldId('questionEn')}
          label={t('admin.content.faq.questionEn')}
          error={errorText('questionEn')}
        >
          <Input
            {...register('questionEn')}
            {...fieldAria(fieldId('questionEn'), errorText('questionEn'))}
            autoComplete="off"
            dir="ltr"
            disabled={pending}
          />
        </FormField>
      </div>

      <FormField
        id={fieldId('answerHe')}
        label={t('admin.content.faq.answerHe')}
        error={errorText('answerHe')}
      >
        <Textarea
          {...register('answerHe')}
          {...fieldAria(fieldId('answerHe'), errorText('answerHe'))}
          rows={4}
          disabled={pending}
        />
      </FormField>

      <FormField
        id={fieldId('answerEn')}
        label={t('admin.content.faq.answerEn')}
        error={errorText('answerEn')}
      >
        <Textarea
          {...register('answerEn')}
          {...fieldAria(fieldId('answerEn'), errorText('answerEn'))}
          rows={4}
          dir="ltr"
          disabled={pending}
        />
      </FormField>

      <div className="flex min-h-11 items-center gap-2">
        <Controller
          control={control}
          name="isActive"
          render={({ field }) => (
            <Checkbox
              id={fieldId('isActive')}
              checked={field.value}
              onCheckedChange={(checked) => field.onChange(checked === true)}
              onBlur={field.onBlur}
              disabled={pending}
            />
          )}
        />
        <Label htmlFor={fieldId('isActive')} className="cursor-pointer text-[15px] font-light">
          {t('admin.content.faq.isActive')}
        </Label>
      </div>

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
