import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { PublishedPhotoPicker } from './PublishedPhotoPicker';
import { HERO_PHOTOS_MAX, HERO_PHOTOS_MIN } from './site-settings.schema';

interface HeroPickerProps {
  /** The selected hero photo ids in display order (the form's `heroPhotoIds`). */
  value: string[];
  onChange: (ids: string[]) => void;
  /** Translated error for the whole selection, from the schema or from the server. */
  error?: string | undefined;
  disabled?: boolean | undefined;
}

/**
 * The hero photo selection of the Site settings tab: two to four published photos in the order they will
 * appear on the home page. A fifth click is refused on the spot with an explanation; the two-to-four rule
 * itself is checked by the schema on submit with the same code the server returns.
 */
export function HeroPicker({ value, onChange, error, disabled }: HeroPickerProps) {
  const { t } = useTranslation();
  const [refused, setRefused] = useState(false);

  function change(ids: string[]) {
    setRefused(false);
    onChange(ids);
  }

  return (
    <div className="flex flex-col gap-2.5">
      <div className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1">
        <span id="heroPhotoIds-label" className="text-sm font-semibold text-ink">
          {t('admin.content.settings.heroHeading')}
        </span>
        <span className="text-[13px] text-ink-muted">
          {t('admin.content.settings.heroCount', { selected: value.length, max: HERO_PHOTOS_MAX })}
        </span>
      </div>
      <p className="m-0 text-[13px] text-ink-muted">
        {t('admin.content.settings.heroHint', { min: HERO_PHOTOS_MIN, max: HERO_PHOTOS_MAX })}
      </p>

      <PublishedPhotoPicker
        value={value}
        onChange={change}
        max={HERO_PHOTOS_MAX}
        onRefused={() => setRefused(true)}
        label={t('admin.content.settings.heroHeading')}
        disabled={disabled}
      />

      {refused && (
        <p role="alert" className="m-0 text-[13px] font-semibold text-accent">
          {t('admin.content.settings.heroMax', { max: HERO_PHOTOS_MAX })}
        </p>
      )}
      {error && (
        <p
          id="heroPhotoIds-error"
          role="alert"
          className="m-0 text-[13px] font-semibold text-accent"
        >
          {error}
        </p>
      )}
    </div>
  );
}
