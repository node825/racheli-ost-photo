import { request } from '@/api/http-client';

// `GET /health` sits outside `/api` and outside the OpenAPI document, so its shape is typed here from the
// server's HealthEndpoints.WriteJsonAsync. The server answers 503 when the report is Unhealthy; the HTTP
// client turns that into an ApiError, so the body is only available while the API is up.

export type HealthStatus = 'Healthy' | 'Degraded' | 'Unhealthy';

/** Names registered in the server's Program.cs. */
export const HEALTH_CHECKS = {
  database: 'database',
  media: 'media-folder',
} as const;

export interface HealthCheckEntry {
  name: string;
  status: HealthStatus;
  description: string | null;
  durationMs: number;
}

export interface HealthReport {
  status: HealthStatus;
  totalDurationMs: number;
  checks: HealthCheckEntry[];
}

export const healthService = {
  report: (signal?: AbortSignal) => request<HealthReport>('/health', { signal }),
};
