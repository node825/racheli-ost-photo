import { useRef, useState, type ReactNode, type RefObject } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useSearchParams } from 'react-router';

import type { AdminPhotoFilters } from '@/api/query-keys';
import { EmptyState } from '@/components/common/EmptyState';
import { ErrorState } from '@/components/common/ErrorState';
import { QueryBoundary } from '@/components/common/QueryBoundary';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import { toast } from '@/components/ui/toaster';
import { useAdminCategories } from '@/hooks/useAdminCategories';
import { useAdminPhotos, useReorderPhotos, useSetPhotoPublished } from '@/hooks/useAdminPhotos';
import { toSortOrderItems, useDragReorder } from '@/hooks/useDragReorder';
import { usePageTitle } from '@/hooks/usePageTitle';
import { cn } from '@/lib/cn';
import type { CategoryDto, PhotoDto } from '@/types/api';

import { photoFailureText } from './photo-errors';
import { PhotoCard } from './PhotoCard';
import { PhotoEditPanel } from './PhotoEditPanel';
import { parseStatusFilter, PhotoFilters } from './PhotoFilters';
import { UploadZone } from './UploadZone';

const NO_PHOTOS: PhotoDto[] = [];

/**
 * Screen 10 (docs/design/screens/10-admin-photos.html): upload zone, filters, the grid with multi-select
 * and reorder, and the editor for one photo. The filters live in the URL so the dashboard can link to
 * `?status=Unpublished`.
 */
export function PhotosPage() {
  const { t } = useTranslation();
  usePageTitle(t('admin.photos.pageTitle'));

  // The page keeps its own boundary so the heading stands while the categories load, and a failing
  // request shows the error under it instead of replacing the whole page inside the admin shell.
  return (
    <QueryBoundary
      fallback={
        <>
          <PhotosHeader />
          <GridSkeleton />
        </>
      }
      errorFallback={(error, retry) => (
        <>
          <PhotosHeader />
          <ErrorState error={error} onRetry={retry} />
        </>
      )}
    >
      <PhotosWorkspace />
    </QueryBoundary>
  );
}

/** The H1 row of the reference, with the primary action at its end once there is something to upload into. */
function PhotosHeader({ action }: { action?: ReactNode }) {
  const { t } = useTranslation();

  return (
    <header className="flex flex-wrap items-end justify-between gap-3">
      <h1 className="m-0 font-display text-[44px] leading-[1.05] font-medium text-balance">
        {t('admin.photos.title')}
      </h1>
      {action}
    </header>
  );
}

/** Loads the categories, which every part of the screen needs, and shows the no-categories state. */
function PhotosWorkspace() {
  const { t } = useTranslation();
  const { data: categories } = useAdminCategories();
  // The hidden file input lives in the upload zone; the header button opens the same picker.
  const fileInputRef = useRef<HTMLInputElement | null>(null);

  if (categories.length === 0) {
    return (
      <>
        <PhotosHeader />
        <EmptyState
          text={t('admin.photos.empty.categories')}
          className="bg-ground"
          action={
            <Button asChild variant="dark" size="sm">
              <Link to="/admin/catalog">{t('admin.photos.empty.toCatalog')}</Link>
            </Button>
          }
        />
      </>
    );
  }

  return (
    <>
      <PhotosHeader
        action={
          <Button variant="primary" size="sm" onClick={() => fileInputRef.current?.click()}>
            {t('admin.photos.upload.button')}
          </Button>
        }
      />
      <PhotoLibrary categories={categories} fileInputRef={fileInputRef} />
    </>
  );
}

interface PhotoLibraryProps {
  categories: CategoryDto[];
  fileInputRef: RefObject<HTMLInputElement | null>;
}

/** Upload zone, filters, the grid with multi-select and reorder, and the editor for one photo. */
function PhotoLibrary({ categories, fileInputRef }: PhotoLibraryProps) {
  const { t } = useTranslation();
  const [searchParams, setSearchParams] = useSearchParams();
  const [selectedIds, setSelectedIds] = useState<ReadonlySet<string>>(new Set());
  const [editingId, setEditingId] = useState<string | null>(null);
  const [bulkPending, setBulkPending] = useState(false);
  const setPublished = useSetPhotoPublished();
  const reorderPhotos = useReorderPhotos();

  // An unknown slug in the URL reads as "all categories" rather than as a request the server would refuse.
  const filterCategory =
    categories.find((category) => category.slug === searchParams.get('category')) ?? null;
  const filters: AdminPhotoFilters = {
    categorySlug: filterCategory?.slug ?? null,
    status: parseStatusFilter(searchParams.get('status')),
  };

  function setFilters(next: AdminPhotoFilters) {
    const params = new URLSearchParams();

    if (next.categorySlug) {
      params.set('category', next.categorySlug);
    }

    if (next.status && next.status !== 'All') {
      params.set('status', next.status);
    }

    setSearchParams(params, { replace: true });
  }

  const photosQuery = useAdminPhotos(filters);
  const serverItems = photosQuery.data?.items ?? NO_PHOTOS;

  // The order shown between a drop and the refetch that confirms it. It is tied to the server list it was
  // built from: when a new list arrives (or the move fails), the override no longer matches and is dropped.
  const [override, setOverride] = useState<{ base: PhotoDto[]; next: PhotoDto[] } | null>(null);
  const items = override && override.base === serverItems ? override.next : serverItems;

  // Sort order is per category, and the reorder endpoint renumbers the whole list it is given. With every
  // category on screen, or only the published (or unpublished) half of one, the list is not a category's
  // order, so moving a card would renumber a subset and collide with the photos that are not shown.
  // Reordering is therefore offered only for one category with the status filter at "All".
  const canReorder = filterCategory !== null && filters.status === 'All';
  const reorder = useDragReorder(items, (next) => {
    setOverride({ base: serverItems, next });
    reorderPhotos.mutate(toSortOrderItems(next), {
      onError: (error) => {
        setOverride(null);
        toast.error(photoFailureText(t, error));
      },
    });
  });

  const categoryNames = new Map(categories.map((category) => [category.id, category.name]));
  const selected = items.filter((photo) => selectedIds.has(photo.id));
  const editing = items.find((photo) => photo.id === editingId) ?? null;

  function toggleSelected(id: string, isSelected: boolean) {
    setSelectedIds((current) => {
      const next = new Set(current);

      if (isSelected) {
        next.add(id);
      } else {
        next.delete(id);
      }

      return next;
    });
  }

  // One request per photo, in sequence: the API is rate limited per IP, and the selection is small.
  async function publishSelected(isPublished: boolean) {
    const ids = selected.map((photo) => photo.id);
    setBulkPending(true);
    let failed = 0;

    for (const id of ids) {
      try {
        await setPublished.mutateAsync({ id, isPublished });
      } catch {
        failed += 1;
      }
    }

    setBulkPending(false);
    setSelectedIds(new Set());

    const done = ids.length - failed;

    if (done > 0) {
      toast.success(
        t(isPublished ? 'admin.photos.bulk.published' : 'admin.photos.bulk.unpublished', {
          count: done,
        }),
      );
    }

    if (failed > 0) {
      toast.error(t('admin.photos.bulk.partial', { failed, total: ids.length }));
    }
  }

  const total = photosQuery.data?.totalCount;
  const summary =
    total === undefined
      ? undefined
      : [
          t('admin.photos.countLine', { count: total }),
          filters.status === 'All'
            ? t('admin.photos.summary', {
                published: items.filter((photo) => photo.isPublished).length,
                pending: items.filter((photo) => !photo.isPublished).length,
              })
            : null,
          canReorder ? t('admin.photos.reorderHint') : t('admin.photos.reorderLocked'),
        ]
          .filter((part) => part !== null)
          .join(' · ');

  return (
    <>
      <UploadZone categories={categories} filterCategory={filterCategory} inputRef={fileInputRef} />

      <PhotoFilters
        categories={categories}
        filters={filters}
        onChange={setFilters}
        summary={summary}
      />

      {selected.length > 0 && (
        <div
          role="toolbar"
          aria-label={t('admin.photos.bulk.selected', { count: selected.length })}
          className="flex flex-wrap items-center gap-2.5 rounded-[18px] bg-ground px-4 py-2.5"
        >
          <p className="m-0 me-auto text-sm font-semibold">
            {t('admin.photos.bulk.selected', { count: selected.length })}
          </p>
          <Button
            variant="outline"
            size="sm"
            disabled={bulkPending}
            onClick={() => void publishSelected(true)}
          >
            {t('admin.photos.bulk.publish')}
          </Button>
          <Button
            variant="outline"
            size="sm"
            disabled={bulkPending}
            onClick={() => void publishSelected(false)}
          >
            {t('admin.photos.bulk.unpublish')}
          </Button>
          <Button
            variant="ghost"
            size="sm"
            disabled={bulkPending}
            onClick={() => setSelectedIds(new Set())}
          >
            {t('admin.photos.bulk.clear')}
          </Button>
        </div>
      )}

      <div
        className={cn(
          'grid items-start gap-6',
          editing && 'lg:grid-cols-[minmax(0,1fr)_minmax(300px,380px)]',
        )}
      >
        {photosQuery.isPending ? (
          <GridSkeleton />
        ) : photosQuery.isError ? (
          <ErrorState error={photosQuery.error} onRetry={() => void photosQuery.refetch()} />
        ) : items.length === 0 ? (
          <EmptyState text={t('admin.photos.empty.photos')} className="bg-ground" />
        ) : (
          <ul
            aria-label={t('admin.photos.grid.label')}
            aria-busy={photosQuery.isFetching && photosQuery.isPlaceholderData}
            className={cn(
              'm-0 grid list-none grid-cols-2 gap-3.5 p-0 transition-opacity sm:grid-cols-3 lg:grid-cols-4',
              editing ? 'xl:grid-cols-4' : 'xl:grid-cols-6',
              photosQuery.isPlaceholderData && 'opacity-60',
            )}
          >
            {items.map((photo) => (
              <PhotoCard
                key={photo.id}
                photo={photo}
                categoryName={categoryNames.get(photo.categoryId) ?? ''}
                selected={selectedIds.has(photo.id)}
                editing={photo.id === editingId}
                onToggleSelected={(isSelected) => toggleSelected(photo.id, isSelected)}
                onEdit={() => setEditingId(photo.id === editingId ? null : photo.id)}
                reorder={canReorder ? reorder : null}
              />
            ))}
          </ul>
        )}

        {editing && (
          <PhotoEditPanel
            key={editing.id}
            photo={editing}
            categories={categories}
            onClose={() => setEditingId(null)}
          />
        )}
      </div>
    </>
  );
}

/** Six square tiles, the shape of the grid, while the first page loads. */
function GridSkeleton() {
  return (
    <div
      aria-busy="true"
      className="grid grid-cols-2 gap-3.5 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-6"
    >
      {Array.from({ length: 6 }, (_, index) => (
        <Skeleton key={index} className="aspect-square w-full rounded-[16px]" />
      ))}
    </div>
  );
}
