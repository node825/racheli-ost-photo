import { useTranslation } from 'react-i18next';

import type { AdminPhotoFilters } from '@/api/query-keys';
import { Label } from '@/components/ui/label';
import { Select } from '@/components/ui/select';
import type { CategoryDto, PhotoStatusFilter } from '@/types/api';

const STATUS_VALUES: readonly NonNullable<PhotoStatusFilter>[] = [
  'All',
  'Published',
  'Unpublished',
];

/** Reads the `status` search parameter; anything unknown means "All". */
export function parseStatusFilter(value: string | null): NonNullable<PhotoStatusFilter> {
  return STATUS_VALUES.find((status) => status === value) ?? 'All';
}

interface PhotoFiltersProps {
  categories: CategoryDto[];
  filters: AdminPhotoFilters;
  onChange: (next: AdminPhotoFilters) => void;
  /** The count line and reorder hint shown at the end of the row. */
  summary?: string | undefined;
}

/**
 * The category and status selects of screen 10. Both values live in the URL (`?category=&status=`), so the
 * dashboard can link straight to the unpublished photos and the browser's back button undoes a filter.
 */
export function PhotoFilters({ categories, filters, onChange, summary }: PhotoFiltersProps) {
  const { t } = useTranslation();

  return (
    <div className="flex flex-wrap items-center gap-x-4 gap-y-2.5">
      <div className="flex items-center gap-2">
        <Label htmlFor="photo-filter-category" className="whitespace-nowrap">
          {t('admin.photos.filters.category')}
        </Label>
        <Select
          id="photo-filter-category"
          value={filters.categorySlug ?? ''}
          onChange={(event) => onChange({ ...filters, categorySlug: event.target.value || null })}
          className="w-auto min-w-[180px] bg-surface"
        >
          <option value="">{t('admin.photos.filters.allCategories')}</option>
          {categories.map((category) => (
            <option key={category.id} value={category.slug}>
              {category.isActive
                ? category.name
                : `${category.name} ${t('admin.photos.filters.inactiveSuffix')}`}
            </option>
          ))}
        </Select>
      </div>

      <div className="flex items-center gap-2">
        <Label htmlFor="photo-filter-status" className="whitespace-nowrap">
          {t('admin.photos.filters.status')}
        </Label>
        <Select
          id="photo-filter-status"
          value={filters.status ?? 'All'}
          onChange={(event) =>
            onChange({ ...filters, status: parseStatusFilter(event.target.value) })
          }
          className="w-auto min-w-[150px] bg-surface"
        >
          <option value="All">{t('admin.photos.filters.allStatuses')}</option>
          <option value="Published">{t('admin.common.published')}</option>
          <option value="Unpublished">{t('admin.common.unpublished')}</option>
        </Select>
      </div>

      {summary && <p className="m-0 ms-auto text-sm font-light text-ink-muted">{summary}</p>}
    </div>
  );
}
