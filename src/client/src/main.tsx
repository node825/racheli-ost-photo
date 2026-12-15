import '@/styles/globals.css';
import '@/i18n';

import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';

import { App } from '@/app/App';
import { configureAuth } from '@/app/configure-auth';
import { router } from '@/app/router';
import { installGlobalErrorHandlers, setRemoteLogSink } from '@/lib/logger';
import { clientLogsService } from '@/services/client-logs.service';

// The HTTP client learns where the token lives and where to send an admin whose session has ended.
configureAuth(router);

// In Production, browser errors are posted to the API so they reach the server log.
setRemoteLogSink((entry) =>
  clientLogsService.record({
    level: entry.level === 'error' ? 'Error' : entry.level === 'warn' ? 'Warning' : 'Info',
    message: entry.message,
    url: window.location.href,
    userAgent: navigator.userAgent,
    correlationId: null,
    occurredAt: new Date().toISOString(),
  }),
);

installGlobalErrorHandlers();

const container = document.getElementById('root');

if (!container) {
  throw new Error('The #root element is missing from index.html.');
}

createRoot(container).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
