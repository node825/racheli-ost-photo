import { useTranslation } from 'react-i18next';

import { Button } from '@/components/ui/button';
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogTitle,
} from '@/components/ui/dialog';

interface ConfirmDeleteDialogProps {
  open: boolean;
  title: string;
  text: string;
  /** True while the delete request runs; the confirm button waits for it. */
  pending: boolean;
  onConfirm: () => void;
  onCancel: () => void;
}

/** Deleting is the one action on this screen that cannot be undone, so it always asks first. */
export function ConfirmDeleteDialog({
  open,
  title,
  text,
  pending,
  onConfirm,
  onCancel,
}: ConfirmDeleteDialogProps) {
  const { t } = useTranslation();

  return (
    <Dialog open={open} onOpenChange={(next) => !next && onCancel()}>
      <DialogContent className="flex w-[min(100vw-32px,480px)] flex-col gap-4 rounded-[28px] rounded-ee-[70px]">
        <DialogTitle className="m-0 font-display text-[26px] font-medium">{title}</DialogTitle>
        <DialogDescription className="m-0 text-base text-ink-muted">{text}</DialogDescription>
        <div className="flex flex-wrap justify-end gap-3">
          <DialogClose asChild>
            <Button variant="outline" size="sm">
              {t('admin.common.cancel')}
            </Button>
          </DialogClose>
          <Button variant="primary" size="sm" onClick={onConfirm} disabled={pending}>
            {t('admin.common.delete')}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}
