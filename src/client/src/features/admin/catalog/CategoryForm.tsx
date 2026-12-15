import { zodResolver } from '@hookform/resolvers/zod';
import { useState, type ChangeEvent, type ReactNode } from 'react';
import { Controller, useForm, type Control } from 'react-hook-form';
import { useTranslation } from 'react-i18next';

import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogTitle,
} from '@/components/ui/dialog';
import { fieldAria, FormField } from '@/components/ui/form-field';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Skeleton } from '@/components/ui/skeleton';
import { Textarea } from '@/components/ui/textarea';
import { toast } from '@/components/ui/toaster';
import {
  useCreateCategory,
  useDeleteCategory,
  useUpdateCategory,
} from '@/hooks/useAdminCategories';
import { useAdminPhotos } from '@/hooks/useAdminPhotos';
import { cn } from '@/lib/cn';
import { mediaUrlFor } from '@/lib/env';
import type { CategoryDto } from '@/types/api';

import { describeFailure, serverFieldPath, useCatalogErrorText } from './catalog-errors';
import {
  categoryFormValues,
  categorySchema,
  emptyCategoryForm,
  isCategoryField,
  slugify,
  toCreateCategoryRequest,
  toUpdateCategoryRequest,
  type CategoryFormValues,
} from './category.schema';

interface CategoryFormProps {
  /** The category being edited, or null for a new one. */
  category: CategoryDto | null;
  onClose: () => void;
}

/**
 * The side form of the Categories tab (docs/design/screens/11-admin-catalog.html): names, slug,
 * descriptions, listing, active flag and the cover picker. A new category gets its slug suggested from the
 * English name until the slug is typed into; an existing category keeps its slug (public URLs stay stable)
 * and gets its active flag from the row switch, so neither field is editable here. Delete sits behind a
 * confirmation dialog; the server's refusal for a category with photos is shown as a toast.
 */
export function CategoryForm({ category, onClose }: CategoryFormProps) {
  const { t } = useTranslation();
  const errorText = useCatalogErrorText();
  const createCategory = useCreateCategory();
  const updateCategory = useUpdateCategory();
  const deleteCategory = useDeleteCategory();
  const [slugEdited, setSlugEdited] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [confirmingDelete, setConfirmingDelete] = useState(false);
  const isNew = category === null;

  const { register, handleSubmit, setError, setValue, reset, control, formState } =
    useForm<CategoryFormValues>({
      resolver: zodResolver(categorySchema),
      defaultValues: category ? categoryFormValues(category) : emptyCategoryForm,
    });

  const fieldError = (field: keyof CategoryFormValues) => {
    const code = formState.errors[field]?.message;
    return code ? errorText(code) : undefined;
  };

  function suggestSlug(event: ChangeEvent<HTMLInputElement>) {
    if (isNew && !slugEdited) {
      setValue('slug', slugify(event.target.value), { shouldValidate: formState.isSubmitted });
    }
  }

  async function onSubmit(values: CategoryFormValues) {
    setFormError(null);

    try {
      if (category) {
        const saved = await updateCategory.mutateAsync({
          id: category.id,
          body: toUpdateCategoryRequest(values),
        });
        reset(categoryFormValues(saved));
        toast.success(t('admin.catalog.categories.saved'));
      } else {
        await createCategory.mutateAsync(toCreateCategoryRequest(values));
        toast.success(t('admin.catalog.categories.created'));
        onClose();
      }
    } catch (error) {
      applyFailure(error);
    }
  }

  /** Field errors land on their fields, a taken slug on the slug field, anything else on the form line. */
  function applyFailure(error: unknown) {
    const failure = describeFailure(error);

    if (failure.isValidation) {
      let mapped = false;

      for (const [field, codes] of Object.entries(failure.fieldErrors)) {
        const path = serverFieldPath(field);

        if (isCategoryField(path) && codes[0]) {
          setError(path, { type: 'server', message: codes[0] });
          mapped = true;
        }
      }

      if (mapped) {
        return;
      }
    }

    if (failure.code === 'category.slug.taken') {
      setError('slug', { type: 'server', message: failure.code });
      return;
    }

    setFormError(errorText(failure.code));
  }

  async function confirmDelete() {
    if (!category) {
      return;
    }

    try {
      await deleteCategory.mutateAsync(category.id);
      toast.success(t('admin.catalog.categories.deleted'));
      onClose();
    } catch (error) {
      toast.error(errorText(describeFailure(error).code));
    } finally {
      setConfirmingDelete(false);
    }
  }

  const pending = createCategory.isPending || updateCategory.isPending;

  return (
    <>
      <form
        onSubmit={(event) => void handleSubmit(onSubmit)(event)}
        noValidate
        className="flex flex-col gap-3.5"
      >
        <h2 className="m-0 font-display text-[24px] font-medium">
          {category
            ? t('admin.catalog.categories.editTitle', { name: category.name })
            : t('admin.catalog.categories.newTitle')}
        </h2>

        <FormField
          id="category-nameHe"
          label={t('admin.catalog.categories.fields.nameHe')}
          error={fieldError('nameHe')}
        >
          <Input
            {...register('nameHe')}
            {...fieldAria('category-nameHe', fieldError('nameHe'))}
            lang="he"
            dir="rtl"
          />
        </FormField>

        <FormField
          id="category-nameEn"
          label={t('admin.catalog.categories.fields.nameEn')}
          error={fieldError('nameEn')}
        >
          <Input
            {...register('nameEn', { onChange: suggestSlug })}
            {...fieldAria('category-nameEn', fieldError('nameEn'))}
            lang="en"
            dir="ltr"
          />
        </FormField>

        <FormField
          id="category-slug"
          label={t('admin.catalog.categories.fields.slug')}
          error={fieldError('slug')}
          hint={
            isNew
              ? t('admin.catalog.categories.fields.slugHint')
              : t('admin.catalog.categories.fields.slugLocked')
          }
        >
          <Input
            {...register('slug', { onChange: () => setSlugEdited(true) })}
            {...fieldAria(
              'category-slug',
              fieldError('slug'),
              isNew
                ? t('admin.catalog.categories.fields.slugHint')
                : t('admin.catalog.categories.fields.slugLocked'),
            )}
            dir="ltr"
            autoCapitalize="none"
            spellCheck={false}
            readOnly={!isNew}
            className={cn('font-mono', !isNew && 'opacity-70')}
          />
        </FormField>

        <FormField
          id="category-descriptionHe"
          label={t('admin.catalog.categories.fields.descriptionHe')}
          error={fieldError('descriptionHe')}
        >
          <Textarea
            {...register('descriptionHe')}
            {...fieldAria('category-descriptionHe', fieldError('descriptionHe'))}
            rows={3}
            lang="he"
            dir="rtl"
          />
        </FormField>

        <FormField
          id="category-descriptionEn"
          label={t('admin.catalog.categories.fields.descriptionEn')}
          error={fieldError('descriptionEn')}
        >
          <Textarea
            {...register('descriptionEn')}
            {...fieldAria('category-descriptionEn', fieldError('descriptionEn'))}
            rows={3}
            lang="en"
            dir="ltr"
          />
        </FormField>

        {category ? (
          <Controller
            control={control}
            name="coverPhotoId"
            render={({ field }) => (
              <CoverPicker category={category} value={field.value} onChange={field.onChange} />
            )}
          />
        ) : (
          <div className="flex flex-col gap-1.5">
            <span className="text-sm font-semibold text-ink-muted">
              {t('admin.catalog.categories.fields.cover')}
            </span>
            <p className="m-0 text-[13px] text-ink-muted">
              {t('admin.catalog.categories.fields.coverNewHint')}
            </p>
          </div>
        )}

        <CheckboxField
          control={control}
          name="isListed"
          id="category-isListed"
          label={t('admin.catalog.categories.fields.isListed')}
        />
        {isNew && (
          <CheckboxField
            control={control}
            name="isActive"
            id="category-isActive"
            label={t('admin.catalog.categories.fields.isActive')}
          />
        )}

        {formError && (
          <p role="alert" className="m-0 text-sm font-semibold text-accent">
            {formError}
          </p>
        )}

        <div className="mt-1.5 flex flex-wrap items-center justify-end gap-2.5">
          {category && (
            <Button
              variant="ghost"
              size="sm"
              className="me-auto text-accent"
              onClick={() => setConfirmingDelete(true)}
            >
              {t('admin.common.delete')}
            </Button>
          )}
          <Button variant="outline" size="sm" onClick={onClose}>
            {t('admin.common.cancel')}
          </Button>
          <Button type="submit" variant="dark" size="sm" disabled={pending}>
            {t('admin.common.save')}
          </Button>
        </div>
      </form>

      {category && (
        <Dialog open={confirmingDelete} onOpenChange={setConfirmingDelete}>
          <DialogContent className="flex w-[min(100vw-32px,480px)] flex-col gap-4 rounded-ee-[70px]">
            <DialogTitle className="m-0 font-display text-[28px] font-medium">
              {t('admin.catalog.categories.deleteTitle')}
            </DialogTitle>
            <DialogDescription className="m-0 text-base text-ink-muted">
              {t('admin.catalog.categories.deleteText', { name: category.name })}
            </DialogDescription>
            <div className="flex flex-wrap justify-end gap-2.5">
              <DialogClose asChild>
                <Button variant="outline" size="sm">
                  {t('admin.common.cancel')}
                </Button>
              </DialogClose>
              <Button
                variant="primary"
                size="sm"
                disabled={deleteCategory.isPending}
                onClick={() => void confirmDelete()}
              >
                {t('admin.common.delete')}
              </Button>
            </div>
          </DialogContent>
        </Dialog>
      )}
    </>
  );
}

interface CheckboxFieldProps {
  control: Control<CategoryFormValues>;
  name: 'isListed' | 'isActive';
  id: string;
  label: string;
}

/** A Radix checkbox bound to a boolean field, with its label as a 44 px row. */
function CheckboxField({ control, name, id, label }: CheckboxFieldProps) {
  return (
    <div className="flex min-h-11 items-center gap-2">
      <Controller
        control={control}
        name={name}
        render={({ field }) => (
          <Checkbox
            id={id}
            checked={field.value}
            onCheckedChange={(checked) => field.onChange(checked === true)}
            onBlur={field.onBlur}
          />
        )}
      />
      <Label htmlFor={id} className="cursor-pointer text-[15px] font-normal">
        {label}
      </Label>
    </div>
  );
}

interface CoverPickerProps {
  category: CategoryDto;
  value: string;
  onChange: (photoId: string) => void;
}

const COVER_LABEL_ID = 'category-cover-label';

/**
 * The cover photo: "none" plus one thumbnail per published photo of the category, as a radio group. The
 * server refuses any other photo (`category.cover.invalid`), so only those are offered.
 */
function CoverPicker({ category, value, onChange }: CoverPickerProps) {
  const { t } = useTranslation();
  const errorText = useCatalogErrorText();
  const photos = useAdminPhotos({ categorySlug: category.slug, status: 'Published' });
  const items = photos.data?.items ?? [];

  return (
    <div className="flex flex-col gap-1.5">
      <span id={COVER_LABEL_ID} className="text-sm font-semibold">
        {t('admin.catalog.categories.fields.cover')}
      </span>

      {photos.isPending ? (
        <Skeleton className="h-[76px] w-full rounded-[14px]" />
      ) : photos.isError ? (
        <p role="alert" className="m-0 text-[13px] font-semibold text-accent">
          {errorText(describeFailure(photos.error).code)}
        </p>
      ) : items.length === 0 ? (
        <p className="m-0 text-[13px] text-ink-muted">
          {t('admin.catalog.categories.fields.coverEmpty')}
        </p>
      ) : (
        <div role="radiogroup" aria-labelledby={COVER_LABEL_ID} className="flex flex-wrap gap-2.5">
          <CoverOption
            checked={value === ''}
            label={t('admin.catalog.categories.fields.coverNone')}
            onSelect={() => onChange('')}
          >
            <span className="flex size-[72px] items-center justify-center rounded-[14px] border border-dashed border-line-strong px-1 text-center text-[12px] leading-tight text-ink-muted">
              {t('admin.catalog.categories.fields.coverNone')}
            </span>
          </CoverOption>
          {items.map((photo) => (
            <CoverOption
              key={photo.id}
              checked={value === photo.id}
              label={photo.alt || t('common.photoAlt')}
              onSelect={() => onChange(photo.id)}
            >
              <img
                src={mediaUrlFor(photo.urls.thumb)}
                alt=""
                width={72}
                height={72}
                loading="lazy"
                decoding="async"
                className="size-[72px] rounded-[14px] object-cover"
                style={{ backgroundColor: photo.dominantColorHex }}
              />
            </CoverOption>
          ))}
        </div>
      )}

      <p className="m-0 text-[13px] text-ink-muted">
        {t('admin.catalog.categories.fields.coverHint')}
      </p>
    </div>
  );
}

interface CoverOptionProps {
  checked: boolean;
  label: string;
  onSelect: () => void;
  children: ReactNode;
}

function CoverOption({ checked, label, onSelect, children }: CoverOptionProps) {
  return (
    <button
      type="button"
      role="radio"
      aria-checked={checked}
      aria-label={label}
      onClick={onSelect}
      className={cn(
        'rounded-[18px] border-2 p-0.5 transition-colors',
        checked ? 'border-ink' : 'border-transparent hover:border-line-strong',
      )}
    >
      {children}
    </button>
  );
}
