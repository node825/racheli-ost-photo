import { zodResolver } from '@hookform/resolvers/zod';
import { useId, useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { useTranslation } from 'react-i18next';

import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
import { fieldAria, FormField } from '@/components/ui/form-field';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select } from '@/components/ui/select';
import { toast } from '@/components/ui/toaster';
import { useDeletePhoto, useSetPhotoPublished, useUpdatePhoto } from '@/hooks/useAdminPhotos';
import { isApiError } from '@/lib/api-error';
import { mediaUrlFor } from '@/lib/env';
import type { CategoryDto, PhotoDto } from '@/types/api';

import { photoFailureText } from './photo-errors';
import {
  isPhotoField,
  PHOTO_ALT_MAX_LENGTH,
  photoFormFrom,
  photoSchema,
  toUpdatePhotoRequest,
  type PhotoFormValues,
} from './photo.schema';

interface PhotoEditPanelProps {
  photo: PhotoDto;
  categories: CategoryDto[];
  onClose: () => void;
}

/**
 * The editor of screen 10 for one photo: category, date taken, both alt texts and the featured flag are
 * saved together; the published switch takes effect at once through its own endpoint; delete asks first.
 * Mount it with `key={photo.id}` so the form starts afresh for every photo.
 */
export function PhotoEditPanel({ photo, categories, onClose }: PhotoEditPanelProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const fieldId = useId();
  const update = useUpdatePhoto();
  const setPublished = useSetPhotoPublished();
  const remove = useDeletePhoto();
  const [confirmingDelete, setConfirmingDelete] = useState(false);

  const { register, handleSubmit, setError, control, formState } = useForm<PhotoFormValues>({
    resolver: zodResolver(photoSchema),
    defaultValues: photoFormFrom(photo),
  });

  const errorText = (field: keyof PhotoFormValues) => {
    const code = formState.errors[field]?.message;
    return code ? t(`errors.${code}`, { defaultValue: t('errors.validation.invalid') }) : undefined;
  };

  async function onSubmit(values: PhotoFormValues) {
    try {
      await update.mutateAsync({ id: photo.id, body: toUpdatePhotoRequest(values) });
      toast.success(t('admin.photos.edit.saved'));
    } catch (error) {
      if (isApiError(error) && error.isValidation) {
        // Server field errors land on the same fields the client validates.
        for (const [field, codes] of Object.entries(error.fieldErrors)) {
          if (isPhotoField(field) && codes[0]) {
            setError(field, { type: 'server', message: codes[0] });
          }
        }
        return;
      }

      toast.error(photoFailureText(t, error));
    }
  }

  async function togglePublished(isPublished: boolean) {
    try {
      await setPublished.mutateAsync({ id: photo.id, isPublished });
      toast.success(
        t(isPublished ? 'admin.photos.edit.publishedToast' : 'admin.photos.edit.unpublishedToast'),
      );
    } catch (error) {
      // Publishing into an inactive category answers 409 `photo.category_inactive`, explained here.
      toast.error(photoFailureText(t, error));
    }
  }

  async function confirmDelete() {
    try {
      await remove.mutateAsync(photo.id);
      setConfirmingDelete(false);
      toast.success(t('admin.photos.edit.deleted'));
      onClose();
    } catch (error) {
      setConfirmingDelete(false);
      toast.error(photoFailureText(t, error));
    }
  }

  const id = (field: keyof PhotoFormValues) => `${fieldId}-${field}`;
  const busy = update.isPending || remove.isPending;

  return (
    <aside
      aria-labelledby={titleId}
      className="flex flex-col gap-5 rounded-[22px] rounded-ee-[60px] border border-line bg-surface p-5"
    >
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div className="flex flex-col gap-0.5">
          <h2 id={titleId} className="m-0 font-display text-2xl leading-tight font-medium">
            {t('admin.photos.edit.title')}
          </h2>
          <p className="m-0 text-[13px] font-light text-ink-muted" dir="ltr">
            {t('admin.photos.edit.meta', { width: photo.width, height: photo.height })}
          </p>
        </div>
        <Button variant="ghost" size="sm" onClick={onClose} className="px-3 text-sm">
          {t('admin.photos.edit.close')}
        </Button>
      </div>

      <div
        className="overflow-hidden rounded-[16px] rounded-ee-[48px]"
        style={{
          backgroundColor: photo.dominantColorHex || undefined,
          aspectRatio: `${photo.width} / ${photo.height}`,
        }}
      >
        <img
          src={mediaUrlFor(photo.urls.medium)}
          width={photo.width}
          height={photo.height}
          alt={photo.alt || t('common.photoAlt')}
          decoding="async"
          className="block size-full object-cover"
        />
      </div>

      <form
        onSubmit={(event) => void handleSubmit(onSubmit)(event)}
        noValidate
        className="flex flex-col gap-3.5"
      >
        <FormField
          id={id('categoryId')}
          label={t('admin.photos.edit.category')}
          error={errorText('categoryId')}
        >
          <Select
            {...register('categoryId')}
            {...fieldAria(id('categoryId'), errorText('categoryId'))}
          >
            {categories.map((category) => (
              <option key={category.id} value={category.id}>
                {category.isActive
                  ? category.name
                  : `${category.name} ${t('admin.photos.filters.inactiveSuffix')}`}
              </option>
            ))}
          </Select>
        </FormField>

        <FormField
          id={id('takenAt')}
          label={t('admin.photos.edit.takenAt')}
          error={errorText('takenAt')}
        >
          <Input
            {...register('takenAt')}
            {...fieldAria(id('takenAt'), errorText('takenAt'))}
            type="date"
          />
        </FormField>

        <FormField id={id('altHe')} label={t('admin.photos.edit.altHe')} error={errorText('altHe')}>
          <Input
            {...register('altHe')}
            {...fieldAria(id('altHe'), errorText('altHe'))}
            dir="rtl"
            maxLength={PHOTO_ALT_MAX_LENGTH}
          />
        </FormField>

        <FormField id={id('altEn')} label={t('admin.photos.edit.altEn')} error={errorText('altEn')}>
          <Input
            {...register('altEn')}
            {...fieldAria(id('altEn'), errorText('altEn'))}
            dir="ltr"
            maxLength={PHOTO_ALT_MAX_LENGTH}
          />
        </FormField>

        <div className="flex flex-wrap items-center gap-x-5 gap-y-2">
          <div className="flex min-h-11 items-center gap-2">
            <Checkbox
              id={`${fieldId}-published`}
              checked={photo.isPublished}
              disabled={setPublished.isPending}
              onCheckedChange={(checked) => void togglePublished(checked === true)}
            />
            <Label
              htmlFor={`${fieldId}-published`}
              className="cursor-pointer text-[15px] font-light"
            >
              {t('admin.photos.edit.published')}
            </Label>
          </div>

          <div className="flex min-h-11 items-center gap-2">
            <Controller
              control={control}
              name="isFeatured"
              render={({ field }) => (
                <Checkbox
                  id={id('isFeatured')}
                  checked={field.value}
                  onCheckedChange={(checked) => field.onChange(checked === true)}
                  onBlur={field.onBlur}
                />
              )}
            />
            <Label htmlFor={id('isFeatured')} className="cursor-pointer text-[15px] font-light">
              {t('admin.photos.edit.featured')}
            </Label>
          </div>
        </div>

        <div className="flex flex-wrap items-center justify-end gap-2.5 pt-1">
          <Button
            variant="outline"
            size="sm"
            disabled={busy}
            onClick={() => setConfirmingDelete(true)}
            className="border-line-strong text-ink-muted hover:border-ink"
          >
            {t('admin.common.delete')}
          </Button>
          <Button type="submit" variant="dark" size="sm" disabled={busy}>
            {t('admin.common.save')}
          </Button>
        </div>
      </form>

      <Dialog open={confirmingDelete} onOpenChange={setConfirmingDelete}>
        <DialogContent className="flex max-w-[440px] flex-col gap-4 rounded-ee-[70px]">
          <DialogTitle className="m-0 font-display text-2xl leading-tight font-medium">
            {t('admin.photos.edit.deleteTitle')}
          </DialogTitle>
          <DialogDescription className="m-0 text-base text-ink-muted">
            {t('admin.photos.edit.deleteText')}
          </DialogDescription>
          <div className="flex flex-wrap justify-end gap-2.5">
            <Button variant="outline" size="sm" onClick={() => setConfirmingDelete(false)}>
              {t('admin.common.cancel')}
            </Button>
            <Button
              variant="primary"
              size="sm"
              disabled={remove.isPending}
              onClick={() => void confirmDelete()}
            >
              {t('admin.common.delete')}
            </Button>
          </div>
        </DialogContent>
      </Dialog>
    </aside>
  );
}
