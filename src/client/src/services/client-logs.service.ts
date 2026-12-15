import { request } from '@/api/http-client';
import type { RecordClientLogCommand } from '@/types/api';

export const clientLogsService = {
  /** Posts a browser-side failure so it lands in the server log. Answers 202 with no body. */
  record: (entry: RecordClientLogCommand) =>
    request<void>('/api/v1/client-logs', { method: 'POST', body: entry }),
};
