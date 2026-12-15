import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { EmptyState } from '@/components/common/EmptyState';
import { ReorderControls } from '@/components/common/ReorderControls';
import { Button } from '@/components/ui/button';
import { toast } from '@/components/ui/toaster';
import {
  useAdminPackages,
  useReorderPackages,
  useSetPackageActive,
} from '@/hooks/useAdminPackages';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { toSortOrderItems, useDragReorder } from '@/hooks/useDragReorder';
import { directionOf, otherLanguage, type Language } from '@/i18n';
import { cn } from '@/lib/cn';
import { localeOf } from '@/lib/format';

import { describeFailure, useCatalogErrorText } from './catalog-errors';
import { PackageForm } from './PackageForm';
import { StatusBadge } from './StatusBadge';
import { ToggleSwitch } from './ToggleSwitch';

type Editor = { mode: 'closed' } | { mode: 'create' } | { mode: 'edit'; id: string };

/** Shekels as the admin typed them: "750 ILS" or "1,250.50 ILS" in the locale's currency format. */
export function formatPackagePrice(amount: number, language: Language): string {
  return new Intl.NumberFormat(localeOf(language), {
    style: 'currency',
    currency: 'ILS',
    minimumFractionDigits: 0,
    maximumFractionDigits: 2,
  }).format(amount);
}

/**
 * The Packages tab: one draggable card per package with its price, length, photo count, badges, reorder
 * buttons and active switch, next to the side form that creates or edits one package at a time. There is
 * no delete endpoint for packages (bookings refer to them); an unwanted package is switched off.
 */
export function PackagesTab() {
  const { t } = useTranslation();
  const language = useCurrentLanguage();
  const errorText = useCatalogErrorText();
  const { data: packages } = useAdminPackages();
  const reorderPackages = useReorderPackages();
  const setActive = useSetPackageActive();
  const [editor, setEditor] = useState<Editor>({ mode: 'closed' });

  const showFailure = (error: unknown) => toast.error(errorText(describeFailure(error).code));

  const reorder = useDragReorder(packages, (next) =>
    reorderPackages.mutate(toSortOrderItems(next), { onError: showFailure }),
  );

  const editing =
    editor.mode === 'edit' ? (packages.find((pkg) => pkg.id === editor.id) ?? null) : null;
  const panel: Editor = editor.mode === 'edit' && !editing ? { mode: 'closed' } : editor;
  const closeEditor = () => setEditor({ mode: 'closed' });

  const other = otherLanguage(language);

  return (
    <div className="grid items-start gap-[22px] lg:grid-cols-[1.5fr_1fr]">
      <section
        aria-label={t('admin.catalog.tabs.packages')}
        className="flex min-w-0 flex-col gap-3"
      >
        <div className="flex flex-wrap items-center justify-between gap-3">
          <p className="m-0 text-sm text-ink-muted">{t('admin.catalog.packages.dragHint')}</p>
          <Button variant="primary" size="sm" onClick={() => setEditor({ mode: 'create' })}>
            {t('admin.catalog.packages.add')}
          </Button>
        </div>

        {packages.length === 0 ? (
          <EmptyState text={t('admin.catalog.packages.empty')} className="border border-line" />
        ) : (
          <ul className="m-0 grid list-none gap-4 p-0 sm:grid-cols-2">
            {packages.map((pkg) => (
              <li
                key={pkg.id}
                {...reorder.itemProps(pkg.id)}
                aria-current={editing?.id === pkg.id ? true : undefined}
                className={cn(
                  'flex cursor-grab flex-col gap-3 rounded-[22px] border border-line bg-surface p-5 transition-opacity',
                  reorder.draggingId === pkg.id && 'opacity-50',
                  editing?.id === pkg.id && 'border-ink',
                )}
              >
                <div className="flex items-start justify-between gap-3">
                  <h3 className="m-0 font-display text-[24px] leading-tight font-medium">
                    {pkg.name}
                  </h3>
                  <div className="flex flex-wrap justify-end gap-1.5">
                    {pkg.isHighlighted && (
                      <StatusBadge tone="butter">
                        {t('admin.catalog.packages.highlighted')}
                      </StatusBadge>
                    )}
                    {pkg.isSample && (
                      <StatusBadge tone="lilac">{t('admin.catalog.packages.sample')}</StatusBadge>
                    )}
                    <StatusBadge tone={pkg.isActive ? 'sage' : 'line'}>
                      {pkg.isActive ? t('admin.common.active') : t('admin.common.inactive')}
                    </StatusBadge>
                  </div>
                </div>

                <p className="m-0 text-[13px] text-ink-muted" lang={other} dir={directionOf(other)}>
                  {language === 'he' ? pkg.nameEn : pkg.nameHe}
                </p>

                <p className="m-0 text-[15px]">
                  {t('admin.catalog.packages.duration', { count: pkg.durationMinutes })}
                  {' · '}
                  {t('admin.catalog.packages.includedPhotos', { count: pkg.includedPhotos })}
                  {' · '}
                  <span dir="ltr" className="font-semibold tabular-nums">
                    {formatPackagePrice(pkg.priceIls, language)}
                  </span>
                </p>

                <p className="m-0 text-[13px] text-ink-muted">
                  {t('admin.catalog.packages.featuresCount', { count: pkg.features.length })}
                </p>

                <div className="mt-auto flex flex-wrap items-center justify-between gap-2 border-t border-line pt-3">
                  <ReorderControls
                    itemLabel={pkg.name}
                    canMoveUp={reorder.canMoveUp(pkg.id)}
                    canMoveDown={reorder.canMoveDown(pkg.id)}
                    onMoveUp={() => reorder.moveUp(pkg.id)}
                    onMoveDown={() => reorder.moveDown(pkg.id)}
                  />
                  <div className="flex items-center gap-1">
                    <ToggleSwitch
                      checked={pkg.isActive}
                      label={t('admin.catalog.packages.toggleActive', { name: pkg.name })}
                      disabled={setActive.isPending && setActive.variables?.id === pkg.id}
                      onCheckedChange={(isActive) =>
                        setActive.mutate({ id: pkg.id, isActive }, { onError: showFailure })
                      }
                    />
                    <Button
                      variant="ghost"
                      size="sm"
                      className="text-accent"
                      aria-label={t('admin.catalog.packages.editAria', { name: pkg.name })}
                      onClick={() => setEditor({ mode: 'edit', id: pkg.id })}
                    >
                      {t('admin.common.edit')}
                    </Button>
                  </div>
                </div>
              </li>
            ))}
          </ul>
        )}
      </section>

      <aside
        aria-label={t('admin.catalog.packages.panelTitle')}
        className="rounded-[22px] rounded-ee-[70px] border border-line bg-ground p-5 sm:p-6"
      >
        {panel.mode === 'closed' ? (
          <div className="flex flex-col gap-2">
            <h2 className="m-0 font-display text-[24px] font-medium">
              {t('admin.catalog.packages.panelTitle')}
            </h2>
            <p className="m-0 text-[15px] text-ink-muted">
              {t('admin.catalog.packages.panelHint')}
            </p>
          </div>
        ) : (
          <PackageForm
            key={panel.mode === 'edit' ? panel.id : 'new'}
            pkg={editing}
            onClose={closeEditor}
          />
        )}
      </aside>
    </div>
  );
}
