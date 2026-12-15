import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';

import { CloudVector } from '@/components/common/Vectors';
import { Button } from '@/components/ui/button';
import { useLocalizedPath } from '@/hooks/useLanguage';
import { isApiError } from '@/lib/api-error';
import { cn } from '@/lib/cn';

interface ErrorStateProps {
  error: unknown;
  onRetry?: () => void;
  className?: string;
}

/**
 * The one error presentation: a translated message from the API error code, a copyable trace id for
 * server failures, "try again", and a way home. A 404 reads as "not found" rather than as a failure.
 */
export function ErrorState({ error, onRetry, className }: ErrorStateProps) {
  const { t } = useTranslation();
  const localized = useLocalizedPath();
  const [copied, setCopied] = useState(false);

  const apiError = isApiError(error) ? error : null;
  const notFound = apiError?.isNotFound ?? false;
  const title = notFound
    ? t('notFound.title')
    : apiError
      ? t(`errors.${apiError.errorCode}`, { defaultValue: t('error.title') })
      : t('error.title');
  const text = notFound ? t('notFound.text') : t('error.text');
  const traceId = apiError?.traceId ?? null;

  async function copyTraceId() {
    if (!traceId) {
      return;
    }

    try {
      await navigator.clipboard.writeText(traceId);
      setCopied(true);
    } catch {
      setCopied(false);
    }
  }

  return (
    <div
      role="alert"
      className={cn(
        'flex flex-col items-center gap-4 rounded-[28px] rounded-ee-[70px] bg-surface px-8 py-12 text-center',
        className,
      )}
    >
      <CloudVector className="size-20" />
      <h2 className="display-3 m-0">{title}</h2>
      <p className="m-0 max-w-md text-[17px] text-ink-muted">{text}</p>

      {traceId && !notFound && (
        <p className="m-0 flex flex-wrap items-center justify-center gap-3 text-sm text-ink-muted">
          <span dir="ltr" className="font-mono">
            {t('common.traceId', { traceId })}
          </span>
          <Button variant="ghost" size="sm" onClick={copyTraceId}>
            {copied ? t('common.copied') : t('common.copyTraceId')}
          </Button>
        </p>
      )}

      <div className="flex flex-wrap justify-center gap-3">
        {onRetry && !notFound && (
          <Button variant="dark" size="sm" onClick={onRetry}>
            {t('common.tryAgain')}
          </Button>
        )}
        <Button asChild variant="outline" size="sm">
          <Link to={localized()}>{t('common.backHome')}</Link>
        </Button>
      </div>
    </div>
  );
}
