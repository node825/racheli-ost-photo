import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { EmptyState } from '@/components/common/EmptyState';
import { ReorderControls } from '@/components/common/ReorderControls';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
import { toast } from '@/components/ui/toaster';
import { useAdminFaq, useDeleteFaqItem, useReorderFaq } from '@/hooks/useAdminFaq';
import { toSortOrderItems, useDragReorder } from '@/hooks/useDragReorder';
import { cn } from '@/lib/cn';
import type { FaqItemDto, FaqSection } from '@/types/api';

import { ConfirmDeleteDialog } from './ConfirmDeleteDialog';
import { FAQ_SECTIONS } from './faq-item.schema';
import { FaqItemForm, type FaqEditor } from './FaqItemForm';
import { formErrorMessage } from './form-errors';

/**
 * The FAQ tab: every question grouped by section in page order. Rows reorder inside their section by
 * dragging or with the move buttons; each move sends that section's full order. Adding and
 * editing open the editor dialog, deleting asks first.
 */
export function FaqTab() {
  const { t } = useTranslation();
  const { data: items } = useAdminFaq();
  const reorder = useReorderFaq();
  const remove = useDeleteFaqItem();
  const [editor, setEditor] = useState<FaqEditor | null>(null);
  const [deleting, setDeleting] = useState<FaqItemDto | null>(null);

  const bySection = useMemo(() => groupBySection(items), [items]);

  async function saveOrder(next: FaqItemDto[]) {
    try {
      await reorder.mutateAsync(toSortOrderItems(next));
    } catch (error) {
      toast.error(formErrorMessage(t, error));
    }
  }

  async function confirmDelete() {
    if (!deleting) {
      return;
    }

    try {
      await remove.mutateAsync(deleting.id);
      toast.success(t('admin.content.faq.deleted'));
      setDeleting(null);
    } catch (error) {
      toast.error(formErrorMessage(t, error));
    }
  }

  const addButton = (
    <Button
      variant="outline"
      size="sm"
      onClick={() => setEditor({ mode: 'create', section: FAQ_SECTIONS[0] })}
    >
      {t('admin.content.faq.add')}
    </Button>
  );

  return (
    <section className="flex flex-col gap-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 font-display text-[24px] font-medium">
          {t('admin.content.faq.heading')}
        </h2>
        {addButton}
      </div>

      {items.length === 0 ? (
        <EmptyState
          text={t('admin.content.faq.empty')}
          action={addButton}
          className="border border-line"
        />
      ) : (
        FAQ_SECTIONS.map((section) => (
          <FaqSectionList
            key={section}
            section={section}
            items={bySection[section]}
            busy={reorder.isPending}
            onReorder={(next) => void saveOrder(next)}
            onAdd={() => setEditor({ mode: 'create', section })}
            onEdit={(item) => setEditor({ mode: 'edit', item })}
            onDelete={setDeleting}
          />
        ))
      )}

      <Dialog open={editor !== null} onOpenChange={(open) => !open && setEditor(null)}>
        <DialogContent className="flex max-h-[calc(100dvh-32px)] w-[min(100vw-32px,720px)] flex-col gap-5 overflow-y-auto rounded-[28px] rounded-ee-[70px]">
          <DialogTitle className="m-0 font-display text-[26px] font-medium">
            {editor?.mode === 'edit'
              ? t('admin.content.faq.editTitle')
              : t('admin.content.faq.addTitle')}
          </DialogTitle>
          <DialogDescription className="sr-only">
            {t('admin.content.faq.heading')}
          </DialogDescription>
          {editor && (
            <FaqItemForm
              key={editor.mode === 'edit' ? editor.item.id : `new-${editor.section}`}
              editor={editor}
              onSaved={() => setEditor(null)}
            />
          )}
        </DialogContent>
      </Dialog>

      <ConfirmDeleteDialog
        open={deleting !== null}
        title={t('admin.content.faq.deleteTitle')}
        text={t('admin.content.faq.deleteText', { question: deleting?.question ?? '' })}
        pending={remove.isPending}
        onConfirm={() => void confirmDelete()}
        onCancel={() => setDeleting(null)}
      />
    </section>
  );
}

interface FaqSectionListProps {
  section: FaqSection;
  /** This section's items in display order. */
  items: FaqItemDto[];
  /** True while a reorder is being saved; the move buttons wait for it. */
  busy: boolean;
  onReorder: (next: FaqItemDto[]) => void;
  onAdd: () => void;
  onEdit: (item: FaqItemDto) => void;
  onDelete: (item: FaqItemDto) => void;
}

/** One section's rows with the drag handles and move buttons; the hook needs its own instance per list. */
function FaqSectionList({
  section,
  items,
  busy,
  onReorder,
  onAdd,
  onEdit,
  onDelete,
}: FaqSectionListProps) {
  const { t } = useTranslation();
  const reorder = useDragReorder(items, onReorder);
  const title = t(`faq.sections.${section}`);
  const headingId = `faq-section-${section}`;

  return (
    <section
      aria-labelledby={headingId}
      className="flex flex-col gap-2 rounded-[22px] border border-line bg-surface p-5"
    >
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h3 id={headingId} className="m-0 font-display text-[20px] font-medium">
          {title}
        </h3>
        <Button
          variant="ghost"
          size="sm"
          aria-label={t('admin.content.faq.addToSection', { section: title })}
          onClick={onAdd}
        >
          {t('admin.common.add')}
        </Button>
      </div>

      {items.length === 0 ? (
        <p className="m-0 text-sm text-ink-muted">{t('admin.content.faq.sectionEmpty')}</p>
      ) : (
        <ul className="m-0 list-none p-0">
          {items.map((item) => (
            <li
              key={item.id}
              {...reorder.itemProps(item.id)}
              className={cn(
                'flex flex-wrap items-center gap-2 border-b border-line py-2 last:border-b-0',
                reorder.draggingId === item.id && 'opacity-50',
              )}
            >
              <span className="min-w-0 flex-1 text-[15px] font-semibold">{item.question}</span>
              <ActiveBadge active={item.isActive} />
              <ReorderControls
                itemLabel={item.question}
                canMoveUp={!busy && reorder.canMoveUp(item.id)}
                canMoveDown={!busy && reorder.canMoveDown(item.id)}
                onMoveUp={() => reorder.moveUp(item.id)}
                onMoveDown={() => reorder.moveDown(item.id)}
              />
              <Button
                variant="ghost"
                size="sm"
                aria-label={t('admin.content.faq.editAria', { question: item.question })}
                onClick={() => onEdit(item)}
              >
                {t('admin.common.edit')}
              </Button>
              <Button
                variant="ghost"
                size="sm"
                aria-label={t('admin.content.faq.deleteAria', { question: item.question })}
                onClick={() => onDelete(item)}
              >
                {t('admin.common.delete')}
              </Button>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}

/** Sage for a question on the site, the line colour for one switched off, as in the reference. */
function ActiveBadge({ active }: { active: boolean }) {
  const { t } = useTranslation();

  return (
    <span
      className={cn(
        'inline-block rounded-full px-2.5 py-1 text-[12px] font-semibold whitespace-nowrap',
        active ? 'bg-sage text-ink' : 'bg-line text-ink-muted',
      )}
    >
      {active ? t('admin.common.active') : t('admin.common.inactive')}
    </span>
  );
}

/** Splits the flat admin list into the three sections, each sorted by its saved order. */
function groupBySection(items: readonly FaqItemDto[]): Record<FaqSection, FaqItemDto[]> {
  const groups: Record<FaqSection, FaqItemDto[]> = { Before: [], During: [], After: [] };

  for (const item of items) {
    groups[item.section].push(item);
  }

  for (const section of FAQ_SECTIONS) {
    groups[section].sort((a, b) => a.sortOrder - b.sortOrder);
  }

  return groups;
}
