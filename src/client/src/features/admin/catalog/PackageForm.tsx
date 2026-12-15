import { zodResolver } from '@hookform/resolvers/zod';
import { useState, type ChangeEvent } from 'react';
import { Controller, useFieldArray, useForm, type FieldPath } from 'react-hook-form';
import { useTranslation } from 'react-i18next';

import { ReorderControls } from '@/components/common/ReorderControls';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { fieldAria, FormField } from '@/components/ui/form-field';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { toast } from '@/components/ui/toaster';
import { useCreatePackage, useUpdatePackage } from '@/hooks/useAdminPackages';
import { cn } from '@/lib/cn';
import type { PackageDto } from '@/types/api';

import { describeFailure, serverFieldPath, useCatalogErrorText } from './catalog-errors';
import { slugify } from './category.schema';
import {
  emptyPackageFeature,
  emptyPackageForm,
  isPackageFieldPath,
  PACKAGE_MAX_FEATURES,
  PACKAGE_MIN_DURATION_MINUTES,
  packageFormValues,
  packageSchema,
  toCreatePackageRequest,
  toUpdatePackageRequest,
  type PackageFormValues,
} from './package.schema';

interface PackageFormProps {
  /** The package being edited, or null for a new one. */
  pkg: PackageDto | null;
  onClose: () => void;
}

type ScalarField = Exclude<keyof PackageFormValues, 'features'>;

/**
 * The side form of the Packages tab: texts, slug (suggested from the English name for a new package,
 * fixed afterwards), price, length, photo count, the highlight flag and the editable list of included
 * lines. Lines are saved in the order shown; the server numbers them from that order.
 */
export function PackageForm({ pkg, onClose }: PackageFormProps) {
  const { t } = useTranslation();
  const errorText = useCatalogErrorText();
  const createPackage = useCreatePackage();
  const updatePackage = useUpdatePackage();
  const [slugEdited, setSlugEdited] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const isNew = pkg === null;

  const { register, handleSubmit, setError, setValue, reset, control, formState } =
    useForm<PackageFormValues>({
      resolver: zodResolver(packageSchema),
      defaultValues: pkg ? packageFormValues(pkg) : emptyPackageForm,
    });
  const features = useFieldArray({ control, name: 'features' });

  const fieldError = (field: ScalarField) => {
    const code = formState.errors[field]?.message;
    return code ? errorText(code) : undefined;
  };

  const featureError = (index: number, field: 'textHe' | 'textEn') => {
    const code = formState.errors.features?.[index]?.[field]?.message;
    return code ? errorText(code) : undefined;
  };

  const featuresListError = (() => {
    const code = formState.errors.features?.root?.message ?? formState.errors.features?.message;
    return code ? errorText(code) : undefined;
  })();

  function suggestSlug(event: ChangeEvent<HTMLInputElement>) {
    if (isNew && !slugEdited) {
      setValue('slug', slugify(event.target.value), { shouldValidate: formState.isSubmitted });
    }
  }

  async function onSubmit(values: PackageFormValues) {
    setFormError(null);

    try {
      if (pkg) {
        const saved = await updatePackage.mutateAsync({
          id: pkg.id,
          body: toUpdatePackageRequest(values),
        });
        reset(packageFormValues(saved));
        toast.success(t('admin.catalog.packages.saved'));
      } else {
        await createPackage.mutateAsync(toCreatePackageRequest(values));
        toast.success(t('admin.catalog.packages.created'));
        onClose();
      }
    } catch (error) {
      applyFailure(error);
    }
  }

  /** Field errors land on their fields (feature lines included), a taken slug on the slug, the rest on the form line. */
  function applyFailure(error: unknown) {
    const failure = describeFailure(error);

    if (failure.isValidation) {
      let mapped = false;

      for (const [field, codes] of Object.entries(failure.fieldErrors)) {
        const path = serverFieldPath(field);

        if (isPackageFieldPath(path) && codes[0]) {
          setError(path, { type: 'server', message: codes[0] });
          mapped = true;
        }
      }

      if (mapped) {
        return;
      }
    }

    if (failure.code === 'package.slug.taken') {
      setError('slug', { type: 'server', message: failure.code });
      return;
    }

    setFormError(errorText(failure.code));
  }

  const pending = createPackage.isPending || updatePackage.isPending;
  const slugHint = isNew
    ? t('admin.catalog.packages.fields.slugHint')
    : t('admin.catalog.packages.fields.slugLocked');

  return (
    <form
      onSubmit={(event) => void handleSubmit(onSubmit)(event)}
      noValidate
      className="flex flex-col gap-3.5"
    >
      <h2 className="m-0 font-display text-[24px] font-medium">
        {pkg
          ? t('admin.catalog.packages.editTitle', { name: pkg.name })
          : t('admin.catalog.packages.newTitle')}
      </h2>

      <FormField
        id="package-nameHe"
        label={t('admin.catalog.packages.fields.nameHe')}
        error={fieldError('nameHe')}
      >
        <Input
          {...register('nameHe')}
          {...fieldAria('package-nameHe', fieldError('nameHe'))}
          lang="he"
          dir="rtl"
        />
      </FormField>

      <FormField
        id="package-nameEn"
        label={t('admin.catalog.packages.fields.nameEn')}
        error={fieldError('nameEn')}
      >
        <Input
          {...register('nameEn', { onChange: suggestSlug })}
          {...fieldAria('package-nameEn', fieldError('nameEn'))}
          lang="en"
          dir="ltr"
        />
      </FormField>

      <FormField
        id="package-slug"
        label={t('admin.catalog.packages.fields.slug')}
        error={fieldError('slug')}
        hint={slugHint}
      >
        <Input
          {...register('slug', { onChange: () => setSlugEdited(true) })}
          {...fieldAria('package-slug', fieldError('slug'), slugHint)}
          dir="ltr"
          autoCapitalize="none"
          spellCheck={false}
          readOnly={!isNew}
          className={cn('font-mono', !isNew && 'opacity-70')}
        />
      </FormField>

      <FormField
        id="package-descriptionHe"
        label={t('admin.catalog.packages.fields.descriptionHe')}
        error={fieldError('descriptionHe')}
      >
        <Textarea
          {...register('descriptionHe')}
          {...fieldAria('package-descriptionHe', fieldError('descriptionHe'))}
          rows={3}
          lang="he"
          dir="rtl"
        />
      </FormField>

      <FormField
        id="package-descriptionEn"
        label={t('admin.catalog.packages.fields.descriptionEn')}
        error={fieldError('descriptionEn')}
      >
        <Textarea
          {...register('descriptionEn')}
          {...fieldAria('package-descriptionEn', fieldError('descriptionEn'))}
          rows={3}
          lang="en"
          dir="ltr"
        />
      </FormField>

      <div className="grid gap-3.5 sm:grid-cols-3">
        <FormField
          id="package-priceIls"
          label={t('admin.catalog.packages.fields.priceIls')}
          error={fieldError('priceIls')}
        >
          <Input
            {...register('priceIls')}
            {...fieldAria('package-priceIls', fieldError('priceIls'))}
            type="number"
            inputMode="decimal"
            min={0}
            step="0.01"
            dir="ltr"
          />
        </FormField>

        <FormField
          id="package-durationMinutes"
          label={t('admin.catalog.packages.fields.durationMinutes')}
          error={fieldError('durationMinutes')}
        >
          <Input
            {...register('durationMinutes')}
            {...fieldAria('package-durationMinutes', fieldError('durationMinutes'))}
            type="number"
            inputMode="numeric"
            min={PACKAGE_MIN_DURATION_MINUTES}
            step={1}
            dir="ltr"
          />
        </FormField>

        <FormField
          id="package-includedPhotos"
          label={t('admin.catalog.packages.fields.includedPhotos')}
          error={fieldError('includedPhotos')}
        >
          <Input
            {...register('includedPhotos')}
            {...fieldAria('package-includedPhotos', fieldError('includedPhotos'))}
            type="number"
            inputMode="numeric"
            min={1}
            step={1}
            dir="ltr"
          />
        </FormField>
      </div>

      <div className="flex min-h-11 items-center gap-2">
        <Controller
          control={control}
          name="isHighlighted"
          render={({ field }) => (
            <Checkbox
              id="package-isHighlighted"
              checked={field.value}
              onCheckedChange={(checked) => field.onChange(checked === true)}
              onBlur={field.onBlur}
            />
          )}
        />
        <Label htmlFor="package-isHighlighted" className="cursor-pointer text-[15px] font-normal">
          {t('admin.catalog.packages.fields.isHighlighted')}
        </Label>
      </div>

      <fieldset className="m-0 flex min-w-0 flex-col gap-3 border-0 p-0">
        <legend className="mb-1 text-sm font-semibold">
          {t('admin.catalog.packages.fields.features')}
        </legend>
        <p className="m-0 text-[13px] text-ink-muted">
          {t('admin.catalog.packages.fields.featuresHint')}
        </p>

        {features.fields.length === 0 && (
          <p className="m-0 text-[13px] text-ink-muted">
            {t('admin.catalog.packages.fields.featuresEmpty')}
          </p>
        )}

        {features.fields.map((row, index) => {
          const lineLabel = t('admin.catalog.packages.fields.featureLabel', { index: index + 1 });
          const heId = `package-feature-${index}-he`;
          const enId = `package-feature-${index}-en`;

          return (
            <div
              key={row.id}
              className="flex flex-col gap-2.5 rounded-[16px] border border-line bg-surface p-3"
            >
              <div className="flex flex-wrap items-center justify-between gap-2">
                <span className="text-[13px] font-semibold text-ink-muted">{lineLabel}</span>
                <div className="flex items-center gap-1">
                  <ReorderControls
                    itemLabel={lineLabel}
                    canMoveUp={index > 0}
                    canMoveDown={index < features.fields.length - 1}
                    onMoveUp={() => features.move(index, index - 1)}
                    onMoveDown={() => features.move(index, index + 1)}
                  />
                  <Button
                    variant="ghost"
                    size="sm"
                    className="text-accent"
                    aria-label={t('admin.catalog.packages.fields.removeFeature', {
                      index: index + 1,
                    })}
                    onClick={() => features.remove(index)}
                  >
                    {t('admin.catalog.packages.fields.remove')}
                  </Button>
                </div>
              </div>

              <FormField
                id={heId}
                label={t('admin.catalog.packages.fields.featureHe')}
                error={featureError(index, 'textHe')}
              >
                <Input
                  {...register(featurePath(index, 'textHe'))}
                  {...fieldAria(heId, featureError(index, 'textHe'))}
                  lang="he"
                  dir="rtl"
                />
              </FormField>
              <FormField
                id={enId}
                label={t('admin.catalog.packages.fields.featureEn')}
                error={featureError(index, 'textEn')}
              >
                <Input
                  {...register(featurePath(index, 'textEn'))}
                  {...fieldAria(enId, featureError(index, 'textEn'))}
                  lang="en"
                  dir="ltr"
                />
              </FormField>
            </div>
          );
        })}

        {featuresListError && (
          <p role="alert" className="m-0 text-[13px] font-semibold text-accent">
            {featuresListError}
          </p>
        )}

        <Button
          variant="outline"
          size="sm"
          className="self-start"
          disabled={features.fields.length >= PACKAGE_MAX_FEATURES}
          onClick={() => features.append(emptyPackageFeature)}
        >
          {t('admin.catalog.packages.fields.addFeature')}
        </Button>
      </fieldset>

      {formError && (
        <p role="alert" className="m-0 text-sm font-semibold text-accent">
          {formError}
        </p>
      )}

      <div className="mt-1.5 flex flex-wrap items-center justify-end gap-2.5">
        <Button variant="outline" size="sm" onClick={onClose}>
          {t('admin.common.cancel')}
        </Button>
        <Button type="submit" variant="dark" size="sm" disabled={pending}>
          {t('admin.common.save')}
        </Button>
      </div>
    </form>
  );
}

function featurePath(index: number, field: 'textHe' | 'textEn'): FieldPath<PackageFormValues> {
  return `features.${index}.${field}`;
}
