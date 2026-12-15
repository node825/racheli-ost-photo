import { isRouteErrorResponse, useRouteError } from 'react-router';

import { ErrorState } from '@/components/common/ErrorState';
import { NotFoundPage } from '@/features/system/NotFoundPage';
import { ApiError } from '@/lib/api-error';
import { logger } from '@/lib/logger';

/** Route-level error element: a failing page shows the shared error state inside the shell, never a blank screen. */
export function RouteErrorPage() {
  const error = useRouteError();

  if (isRouteErrorResponse(error) && error.status === 404) {
    return <NotFoundPage />;
  }

  // Router errors carry a status; wrap them so ErrorState can read it like an API failure.
  const normalized = isRouteErrorResponse(error)
    ? new ApiError({ status: error.status, errorCode: 'request.failed', detail: error.statusText })
    : error;

  if (!(normalized instanceof ApiError)) {
    logger.error(normalized instanceof Error ? normalized.message : String(normalized));
  }

  return (
    <div className="container-content py-16">
      <ErrorState error={normalized} onRetry={() => window.location.reload()} />
    </div>
  );
}
