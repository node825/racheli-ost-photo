import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { EmptyState } from '@/components/common/EmptyState';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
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
  useAdminTestimonials,
  useDeleteTestimonial,
  useSetTestimonialPublished,
} from '@/hooks/useAdminTestimonials';
import { cn } from '@/lib/cn';
import type { TestimonialDto } from '@/types/api';

import { ConfirmDeleteDialog } from './ConfirmDeleteDialog';
import { formErrorMessage } from './form-errors';
import { TestimonialForm, type TestimonialEditor } from './TestimonialForm';

/**
 * The Testimonials tab: every testimonial, published or not, with a publish toggle on each row, an editor
 * dialog for adding and changing, and a confirmation before deleting.
 */
export function TestimonialsTab() {
  const { t } = useTranslation();
  const { data: testimonials } = useAdminTestimonials();
  const setPublished = useSetTestimonialPublished();
  const remove = useDeleteTestimonial();
  const [editor, setEditor] = useState<TestimonialEditor | null>(null);
  const [deleting, setDeleting] = useState<TestimonialDto | null>(null);

  async function togglePublished(testimonial: TestimonialDto) {
    try {
      await setPublished.mutateAsync({
        id: testimonial.id,
        isPublished: !testimonial.isPublished,
      });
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
      toast.success(t('admin.content.testimonials.deleted'));
      setDeleting(null);
    } catch (error) {
      toast.error(formErrorMessage(t, error));
    }
  }

  const addButton = (
    <Button variant="outline" size="sm" onClick={() => setEditor({ mode: 'create' })}>
      {t('admin.content.testimonials.add')}
    </Button>
  );

  return (
    <section className="flex flex-col gap-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="m-0 font-display text-[24px] font-medium">
          {t('admin.content.testimonials.heading')}
        </h2>
        {addButton}
      </div>

      {testimonials.length === 0 ? (
        <EmptyState
          text={t('admin.content.testimonials.empty')}
          action={addButton}
          className="border border-line"
        />
      ) : (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>{t('admin.content.testimonials.author')}</TableHead>
              <TableHead>{t('admin.content.testimonials.text')}</TableHead>
              <TableHead>{t('admin.content.testimonials.status')}</TableHead>
              <TableHead>
                <span className="sr-only">{t('admin.content.testimonials.actions')}</span>
              </TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {testimonials.map((testimonial) => (
              <TableRow key={testimonial.id}>
                <TableCell className="font-semibold whitespace-nowrap">
                  {testimonial.authorName}
                </TableCell>
                <TableCell className="min-w-[240px] font-light">
                  <p className="m-0 line-clamp-2">{testimonial.text}</p>
                </TableCell>
                <TableCell>
                  <PublishedBadge published={testimonial.isPublished} />
                </TableCell>
                <TableCell>
                  <div className="flex flex-wrap items-center justify-end gap-1">
                    <Button
                      variant="outline"
                      size="sm"
                      aria-label={t(
                        testimonial.isPublished
                          ? 'admin.content.testimonials.unpublishAria'
                          : 'admin.content.testimonials.publishAria',
                        { author: testimonial.authorName },
                      )}
                      disabled={setPublished.isPending}
                      onClick={() => void togglePublished(testimonial)}
                    >
                      {testimonial.isPublished
                        ? t('admin.content.testimonials.unpublish')
                        : t('admin.content.testimonials.publish')}
                    </Button>
                    <Button
                      variant="ghost"
                      size="sm"
                      aria-label={t('admin.content.testimonials.editAria', {
                        author: testimonial.authorName,
                      })}
                      onClick={() => setEditor({ mode: 'edit', testimonial })}
                    >
                      {t('admin.common.edit')}
                    </Button>
                    <Button
                      variant="ghost"
                      size="sm"
                      aria-label={t('admin.content.testimonials.deleteAria', {
                        author: testimonial.authorName,
                      })}
                      onClick={() => setDeleting(testimonial)}
                    >
                      {t('admin.common.delete')}
                    </Button>
                  </div>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      )}

      <Dialog open={editor !== null} onOpenChange={(open) => !open && setEditor(null)}>
        <DialogContent className="flex max-h-[calc(100dvh-32px)] w-[min(100vw-32px,720px)] flex-col gap-5 overflow-y-auto rounded-[28px] rounded-ee-[70px]">
          <DialogTitle className="m-0 font-display text-[26px] font-medium">
            {editor?.mode === 'edit'
              ? t('admin.content.testimonials.editTitle')
              : t('admin.content.testimonials.addTitle')}
          </DialogTitle>
          <DialogDescription className="sr-only">
            {t('admin.content.testimonials.heading')}
          </DialogDescription>
          {editor && (
            <TestimonialForm
              key={editor.mode === 'edit' ? editor.testimonial.id : 'new'}
              editor={editor}
              onSaved={() => setEditor(null)}
            />
          )}
        </DialogContent>
      </Dialog>

      <ConfirmDeleteDialog
        open={deleting !== null}
        title={t('admin.content.testimonials.deleteTitle')}
        text={t('admin.content.testimonials.deleteText', { author: deleting?.authorName ?? '' })}
        pending={remove.isPending}
        onConfirm={() => void confirmDelete()}
        onCancel={() => setDeleting(null)}
      />
    </section>
  );
}

/** Sage for published, butter for a draft: the badge colours of the reference screens. */
function PublishedBadge({ published }: { published: boolean }) {
  const { t } = useTranslation();

  return (
    <span
      className={cn(
        'inline-block rounded-full px-2.5 py-1 text-[13px] font-semibold whitespace-nowrap text-ink',
        published ? 'bg-sage' : 'bg-butter',
      )}
    >
      {published ? t('admin.common.published') : t('admin.common.unpublished')}
    </span>
  );
}
