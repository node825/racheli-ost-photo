import { useTranslation } from 'react-i18next';

import { PublishedPhotoPicker } from './PublishedPhotoPicker';

interface BackgroundPickerProps {
  /** The selected background photo id (the form's `backgroundPhotoId`), or null for the plain ground colour. */
  value: string | null;
  onChange: (id: string | null) => void;
  error?: string | undefined;
  disabled?: boolean | undefined;
}

/**
 * The page background selection of the Site settings tab: one published photo, shown heavily faded behind
 * the content of every public page. Clicking the selected photo again clears it.
 */
export function BackgroundPicker({ value, onChange, error, disabled }: BackgroundPickerProps) {
  const { t } = useTranslation();

  return (
    <div className="flex flex-col gap-2.5">
      <span id="backgroundPhotoId-label" className="text-sm font-semibold text-ink">
        {t('admin.content.settings.backgroundHeading')}
      </span>
      <p className="m-0 text-[13px] text-ink-muted">{t('admin.content.settings.backgroundHint')}</p>

      <PublishedPhotoPicker
        value={value ? [value] : []}
        onChange={(ids) => onChange(ids[0] ?? null)}
        max={1}
        label={t('admin.content.settings.backgroundHeading')}
        disabled={disabled}
      />

      {error && (
        <p
          id="backgroundPhotoId-error"
          role="alert"
          className="m-0 text-[13px] font-semibold text-accent"
        >
          {error}
        </p>
      )}
    </div>
  );
}
