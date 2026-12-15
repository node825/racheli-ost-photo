import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { EmptyState } from '@/components/common/EmptyState';
import { ReorderControls } from '@/components/common/ReorderControls';
import { Button } from '@/components/ui/button';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { toast } from '@/components/ui/toaster';
import {
  useAdminCategories,
  useReorderCategories,
  useSetCategoryActive,
} from '@/hooks/useAdminCategories';
import { useCurrentLanguage } from '@/hooks/useCurrentLanguage';
import { toSortOrderItems, useDragReorder } from '@/hooks/useDragReorder';
import { directionOf, otherLanguage } from '@/i18n';
import { cn } from '@/lib/cn';
import type { CategoryDto } from '@/types/api';

import { describeFailure, useCatalogErrorText } from './catalog-errors';
import { CategoryForm } from './CategoryForm';
import { StatusBadge } from './StatusBadge';
import { ToggleSwitch } from './ToggleSwitch';

type Editor = { mode: 'closed' } | { mode: 'create' } | { mode: 'edit'; id: string };

/**
 * The Categories tab: every category as a draggable table row with its reorder buttons, photo counts,
 * listing badge and active switch, next to the side form that creates or edits one category at a time.
 */
export function CategoriesTab() {
  const { t } = useTranslation();
  const language = useCurrentLanguage();
  const errorText = useCatalogErrorText();
  const { data: categories } = useAdminCategories();
  const reorderCategories = useReorderCategories();
  const setActive = useSetCategoryActive();
  const [editor, setEditor] = useState<Editor>({ mode: 'closed' });

  const showFailure = (error: unknown) => toast.error(errorText(describeFailure(error).code));

  // Every move hands over the whole new order; the list refetches with the server's order afterwards.
  const reorder = useDragReorder(categories, (next) =>
    reorderCategories.mutate(toSortOrderItems(next), { onError: showFailure }),
  );

  const editing =
    editor.mode === 'edit'
      ? (categories.find((category) => category.id === editor.id) ?? null)
      : null;
  // A category deleted elsewhere leaves the editor pointing at nothing; the panel then shows its hint.
  const panel: Editor = editor.mode === 'edit' && !editing ? { mode: 'closed' } : editor;
  const closeEditor = () => setEditor({ mode: 'closed' });

  const other = otherLanguage(language);

  return (
    <div className="grid items-start gap-[22px] lg:grid-cols-[1.5fr_1fr]">
      <section
        aria-label={t('admin.catalog.tabs.categories')}
        className="flex min-w-0 flex-col gap-3"
      >
        <div className="flex flex-wrap items-center justify-between gap-3">
          <p className="m-0 text-sm text-ink-muted">{t('admin.catalog.categories.dragHint')}</p>
          <Button variant="primary" size="sm" onClick={() => setEditor({ mode: 'create' })}>
            {t('admin.catalog.categories.add')}
          </Button>
        </div>

        {categories.length === 0 ? (
          <EmptyState text={t('admin.catalog.categories.empty')} className="border border-line" />
        ) : (
          <Table>
            <TableHeader>
              <TableRow className="bg-ground hover:bg-ground">
                <TableHead className="ps-5">
                  {t('admin.catalog.categories.columns.order')}
                </TableHead>
                <TableHead>{t('admin.catalog.categories.columns.name')}</TableHead>
                <TableHead>{t('admin.catalog.categories.columns.slug')}</TableHead>
                <TableHead>{t('admin.catalog.categories.columns.photos')}</TableHead>
                <TableHead>{t('admin.catalog.categories.columns.listed')}</TableHead>
                <TableHead>{t('admin.catalog.categories.columns.active')}</TableHead>
                <TableHead className="pe-5">
                  <span className="sr-only">{t('admin.catalog.categories.columns.actions')}</span>
                </TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {categories.map((category, index) => (
                <TableRow
                  key={category.id}
                  {...reorder.itemProps(category.id)}
                  aria-selected={editing?.id === category.id ? true : undefined}
                  className={cn(
                    'cursor-grab transition-opacity',
                    reorder.draggingId === category.id && 'opacity-50',
                    editing?.id === category.id && 'bg-ground',
                  )}
                >
                  <TableCell className="ps-5">
                    <div className="flex items-center gap-1">
                      <span className="w-5 text-ink-muted tabular-nums">{index + 1}</span>
                      <ReorderControls
                        itemLabel={category.name}
                        canMoveUp={reorder.canMoveUp(category.id)}
                        canMoveDown={reorder.canMoveDown(category.id)}
                        onMoveUp={() => reorder.moveUp(category.id)}
                        onMoveDown={() => reorder.moveDown(category.id)}
                      />
                    </div>
                  </TableCell>
                  <TableCell>
                    <span className="block font-semibold">{category.name}</span>
                    <span
                      className="block text-[13px] text-ink-muted"
                      lang={other}
                      dir={directionOf(other)}
                    >
                      {otherName(category, language)}
                    </span>
                  </TableCell>
                  <TableCell>
                    <span dir="ltr" className="font-mono text-[13px] text-ink-muted">
                      {category.slug}
                    </span>
                  </TableCell>
                  <TableCell className="tabular-nums">
                    {t('admin.catalog.categories.photoCounts', {
                      published: category.publishedPhotoCount,
                      total: category.totalPhotoCount,
                    })}
                  </TableCell>
                  <TableCell>
                    <StatusBadge tone={category.isListed ? 'sky' : 'line'}>
                      {category.isListed
                        ? t('admin.catalog.categories.listed')
                        : t('admin.catalog.categories.unlisted')}
                    </StatusBadge>
                  </TableCell>
                  <TableCell>
                    <div className="flex items-center gap-2">
                      <ToggleSwitch
                        checked={category.isActive}
                        label={t('admin.catalog.categories.toggleActive', { name: category.name })}
                        disabled={setActive.isPending && setActive.variables?.id === category.id}
                        onCheckedChange={(isActive) =>
                          setActive.mutate({ id: category.id, isActive }, { onError: showFailure })
                        }
                      />
                      <span className="text-[13px]">
                        {category.isActive ? t('admin.common.active') : t('admin.common.inactive')}
                      </span>
                    </div>
                  </TableCell>
                  <TableCell className="pe-5 text-end">
                    <Button
                      variant="ghost"
                      size="sm"
                      className="text-accent"
                      aria-label={t('admin.catalog.categories.editAria', { name: category.name })}
                      onClick={() => setEditor({ mode: 'edit', id: category.id })}
                    >
                      {t('admin.common.edit')}
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
      </section>

      <aside
        aria-label={t('admin.catalog.categories.panelTitle')}
        className="rounded-[22px] rounded-ee-[70px] border border-line bg-ground p-5 sm:p-6"
      >
        {panel.mode === 'closed' ? (
          <div className="flex flex-col gap-2">
            <h2 className="m-0 font-display text-[24px] font-medium">
              {t('admin.catalog.categories.panelTitle')}
            </h2>
            <p className="m-0 text-[15px] text-ink-muted">
              {t('admin.catalog.categories.panelHint')}
            </p>
          </div>
        ) : (
          // The key remounts the form with fresh defaults when another category is picked.
          <CategoryForm
            key={panel.mode === 'edit' ? panel.id : 'new'}
            category={editing}
            onClose={closeEditor}
          />
        )}
      </aside>
    </div>
  );
}

/** The name in the language the table is not showing, so both spellings are always in view. */
function otherName(category: CategoryDto, language: 'he' | 'en'): string {
  return language === 'he' ? category.nameEn : category.nameHe;
}
