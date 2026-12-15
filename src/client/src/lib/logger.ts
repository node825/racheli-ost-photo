import { env } from '@/lib/env';

export type LogLevel = 'debug' | 'info' | 'warn' | 'error';

export interface LogEntry {
  level: LogLevel;
  message: string;
  context?: Record<string, unknown>;
}

type RemoteSink = (entry: LogEntry) => Promise<void>;

const MAX_REMOTE_ENTRIES_PER_PAGE = 20;

let remoteSink: RemoteSink | null = null;
let remoteEntriesSent = 0;

/**
 * Console in Development; in Production, `error` entries are also posted to the API (`POST /client-logs`)
 * so browser failures reach the server log. The sink is registered by main.tsx to avoid an import cycle.
 */
export const logger = {
  debug: (message: string, context?: Record<string, unknown>) => write('debug', message, context),
  info: (message: string, context?: Record<string, unknown>) => write('info', message, context),
  warn: (message: string, context?: Record<string, unknown>) => write('warn', message, context),
  error: (message: string, context?: Record<string, unknown>) => write('error', message, context),
};

export function setRemoteLogSink(sink: RemoteSink | null): void {
  remoteSink = sink;
  remoteEntriesSent = 0;
}

/** Reports uncaught exceptions and unhandled promise rejections through the logger. */
export function installGlobalErrorHandlers(): void {
  window.addEventListener('error', (event) => {
    logger.error(event.message || 'Uncaught error', { source: event.filename, line: event.lineno });
  });

  window.addEventListener('unhandledrejection', (event) => {
    const reason: unknown = event.reason;
    const message = reason instanceof Error ? reason.message : String(reason);
    logger.error(`Unhandled rejection: ${message}`);
  });
}

function write(level: LogLevel, message: string, context?: Record<string, unknown>): void {
  if (env.isDevelopment || level === 'error' || level === 'warn') {
    const method =
      level === 'debug' ? 'debug' : level === 'info' ? 'info' : level === 'warn' ? 'warn' : 'error';
    console[method](`[app] ${message}`, context ?? '');
  }

  if (
    level === 'error' &&
    env.isProduction &&
    remoteSink &&
    remoteEntriesSent < MAX_REMOTE_ENTRIES_PER_PAGE
  ) {
    remoteEntriesSent += 1;
    void remoteSink({ level, message, context }).catch(() => {
      // Logging must never break the page.
    });
  }
}
