import { Toaster as SonnerToaster } from 'sonner';

import { useLanguage } from '@/hooks/useLanguage';
import { directionOf } from '@/i18n';

/** Toast host with the project's tokens. Use `toast` from sonner anywhere to show one. */
export function Toaster() {
  const language = useLanguage();

  return (
    <SonnerToaster
      position="bottom-center"
      dir={directionOf(language)}
      closeButton={false}
      toastOptions={{
        unstyled: true,
        classNames: {
          toast:
            'flex w-full items-center gap-3 rounded-[22px] border border-line bg-surface px-5 py-4 text-ink shadow-none',
          title: 'text-base font-semibold',
          description: 'text-sm text-ink-muted',
          error: 'border-accent',
          success: 'border-sage',
        },
      }}
    />
  );
}

export { toast } from 'sonner';
