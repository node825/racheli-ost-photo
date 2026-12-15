import { useId, useState, type DragEvent, type RefObject } from 'react';
import { useTranslation } from 'react-i18next';

import { Button } from '@/components/ui/button';
import { Label } from '@/components/ui/label';
import { Select } from '@/components/ui/select';
import { toast } from '@/components/ui/toaster';
import { useUploadPhotos } from '@/hooks/useAdminPhotos';
import { isApiError } from '@/lib/api-error';
import { cn } from '@/lib/cn';
import type { CategoryDto } from '@/types/api';

import { photoErrorText } from './photo-errors';
import {
  checkUploadFiles,
  rejectionFromApiError,
  UPLOAD_ACCEPT,
  type UploadRejection,
} from './upload-checks';

interface UploadZoneProps {
  categories: CategoryDto[];
  /** The category the filter has chosen; null for "all", when the zone asks for one itself. */
  filterCategory: CategoryDto | null;
  /** The hidden file input, so the header's "upload" button can open the picker too. */
  inputRef: RefObject<HTMLInputElement | null>;
}

/**
 * The drop area of screen 10: a dashed card that takes dropped or picked files, checks them the way the
 * server will, sends one multipart request with a progress bar and lists what was refused,
 * file by file. Uploading needs a target category: the filter's, or one picked inside the zone.
 */
export function UploadZone({ categories, filterCategory, inputRef }: UploadZoneProps) {
  const { t } = useTranslation();
  const upload = useUploadPhotos();
  const titleId = useId();
  const inputId = useId();
  const categoryId = useId();
  const [pickedCategoryId, setPickedCategoryId] = useState('');
  const [dragOver, setDragOver] = useState(false);
  const [rejection, setRejection] = useState<UploadRejection | null>(null);

  const targetCategoryId = filterCategory?.id ?? pickedCategoryId;
  const canUpload = targetCategoryId !== '' && !upload.isPending;

  async function send(fileList: FileList | null) {
    const files = Array.from(fileList ?? []);

    if (!canUpload || files.length === 0) {
      return;
    }

    const refused = checkUploadFiles(files);

    if (refused) {
      setRejection(refused);
      return;
    }

    setRejection(null);

    try {
      const created = await upload.mutateAsync({ categoryId: targetCategoryId, files });
      toast.success(t('admin.photos.upload.success', { count: created.length }));
    } catch (error) {
      setRejection(
        isApiError(error)
          ? rejectionFromApiError(error, files)
          : { batchCode: 'unknown', files: [] },
      );
    }
  }

  function onDrop(event: DragEvent<HTMLElement>) {
    event.preventDefault();
    setDragOver(false);
    void send(event.dataTransfer.files);
  }

  function onDragOver(event: DragEvent<HTMLElement>) {
    // Without this the browser opens the file instead of handing it over.
    event.preventDefault();
    setDragOver(true);
  }

  return (
    <section
      aria-labelledby={titleId}
      onDrop={onDrop}
      onDragOver={onDragOver}
      onDragLeave={() => setDragOver(false)}
      className={cn(
        'flex flex-col gap-4 rounded-[22px] border-2 border-dashed bg-ground p-5 transition-colors sm:p-6',
        dragOver ? 'border-accent' : 'border-lilac',
      )}
    >
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex min-w-0 flex-col gap-1">
          <h2 id={titleId} className="m-0 font-display text-2xl leading-tight font-medium">
            {t('admin.photos.upload.title')}
          </h2>
          <p className="m-0 text-sm font-light">{t('admin.photos.upload.hint')}</p>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          {!filterCategory && (
            <div className="flex items-center gap-2">
              <Label htmlFor={categoryId} className="whitespace-nowrap">
                {t('admin.photos.upload.targetCategory')}
              </Label>
              <Select
                id={categoryId}
                value={pickedCategoryId}
                onChange={(event) => setPickedCategoryId(event.target.value)}
                className="w-auto min-w-[180px] bg-surface"
              >
                <option value="">{t('admin.photos.upload.pickCategory')}</option>
                {categories.map((category) => (
                  <option key={category.id} value={category.id}>
                    {category.isActive
                      ? category.name
                      : `${category.name} ${t('admin.photos.filters.inactiveSuffix')}`}
                  </option>
                ))}
              </Select>
            </div>
          )}

          <Label htmlFor={inputId} className="sr-only">
            {t('admin.photos.upload.choose')}
          </Label>
          <input
            ref={inputRef}
            id={inputId}
            type="file"
            multiple
            accept={UPLOAD_ACCEPT}
            tabIndex={-1}
            disabled={!canUpload}
            className="sr-only"
            onChange={(event) => {
              void send(event.target.files);
              // So the same files can be picked again after a refusal.
              event.target.value = '';
            }}
          />
          <Button
            variant="chip"
            size="sm"
            disabled={!canUpload}
            onClick={() => inputRef.current?.click()}
            className="border border-line-strong"
          >
            {t('admin.photos.upload.choose')}
          </Button>
        </div>
      </div>

      {!targetCategoryId && (
        <p className="m-0 text-sm font-semibold text-ink-muted">
          {t('admin.photos.upload.pickCategoryFirst')}
        </p>
      )}

      {upload.isPending && (
        <div className="flex flex-col gap-1.5" aria-live="polite">
          <div
            role="progressbar"
            aria-label={t('admin.photos.upload.progressLabel')}
            aria-valuemin={0}
            aria-valuemax={100}
            aria-valuenow={upload.progress}
            className="h-2.5 overflow-hidden rounded-full bg-line"
          >
            <div
              className="h-full rounded-full bg-accent transition-[width]"
              style={{ width: `${upload.progress}%` }}
            />
          </div>
          <p className="m-0 text-sm text-ink-muted">
            {t('admin.photos.upload.uploading', { percent: upload.progress })}
          </p>
        </div>
      )}

      {rejection && (
        <div role="alert" className="flex flex-col gap-1 text-sm font-semibold text-accent">
          <p className="m-0">
            {rejection.batchCode
              ? photoErrorText(t, rejection.batchCode)
              : t('admin.photos.upload.rejected')}
          </p>
          {rejection.files.length > 0 && (
            <ul className="m-0 list-disc ps-5 font-normal text-ink">
              {rejection.files.map((problem) => (
                <li key={`${problem.index}-${problem.code}`}>
                  {t('admin.photos.upload.fileLine', {
                    name: problem.name,
                    message: photoErrorText(t, problem.code),
                  })}
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </section>
  );
}
