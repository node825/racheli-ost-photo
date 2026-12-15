import { QueryErrorResetBoundary } from '@tanstack/react-query';
import { Suspense, type ReactNode } from 'react';
import { useLocation } from 'react-router';

import { ErrorBoundary } from '@/components/common/ErrorBoundary';
import { ErrorState } from '@/components/common/ErrorState';

interface QueryBoundaryProps {
  /** What to show while the data inside is loading (usually skeletons shaped like the content). */
  fallback: ReactNode;
  /** Error UI override; by default the shared ErrorState with a "try again" action. */
  errorFallback?: (error: unknown, retry: () => void) => ReactNode;
  children: ReactNode;
}

/**
 * Suspense plus an error boundary wired to TanStack Query: data hooks suspend while loading and throw on
 * failure; "try again" resets the failed queries and re-renders. Navigating to another route resets it too.
 */
export function QueryBoundary({ fallback, errorFallback, children }: QueryBoundaryProps) {
  const location = useLocation();

  return (
    <QueryErrorResetBoundary>
      {({ reset }) => (
        <ErrorBoundary
          onReset={reset}
          resetKeys={[location.pathname]}
          fallback={(error, retry) =>
            errorFallback ? (
              errorFallback(error, retry)
            ) : (
              <ErrorState error={error} onRetry={retry} />
            )
          }
        >
          <Suspense fallback={fallback}>{children}</Suspense>
        </ErrorBoundary>
      )}
    </QueryErrorResetBoundary>
  );
}
