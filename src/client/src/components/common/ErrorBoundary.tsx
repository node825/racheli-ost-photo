import { Component, type ErrorInfo, type ReactNode } from 'react';

import { logger } from '@/lib/logger';

interface ErrorBoundaryProps {
  /** Renders the error UI; `reset` clears the error and re-renders the children. */
  fallback: (error: unknown, reset: () => void) => ReactNode;
  onReset?: () => void;
  /** When any of these values changes, the boundary resets itself (for example on navigation). */
  resetKeys?: readonly unknown[];
  children: ReactNode;
}

interface ErrorBoundaryState {
  error: unknown;
  hasError: boolean;
}

/** A failing section never takes down the shell: it is replaced by the fallback and reported through the logger. */
export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  state: ErrorBoundaryState = { error: null, hasError: false };

  static getDerivedStateFromError(error: unknown): ErrorBoundaryState {
    return { error, hasError: true };
  }

  componentDidCatch(error: unknown, info: ErrorInfo): void {
    logger.error(error instanceof Error ? error.message : String(error), {
      componentStack: info.componentStack ?? undefined,
    });
  }

  componentDidUpdate(previousProps: ErrorBoundaryProps): void {
    if (this.state.hasError && !sameKeys(previousProps.resetKeys, this.props.resetKeys)) {
      this.reset();
    }
  }

  reset = (): void => {
    this.props.onReset?.();
    this.setState({ error: null, hasError: false });
  };

  render(): ReactNode {
    return this.state.hasError
      ? this.props.fallback(this.state.error, this.reset)
      : this.props.children;
  }
}

function sameKeys(a: readonly unknown[] | undefined, b: readonly unknown[] | undefined): boolean {
  if (a === b) {
    return true;
  }

  if (!a || !b || a.length !== b.length) {
    return false;
  }

  return a.every((value, index) => Object.is(value, b[index]));
}
