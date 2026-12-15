/**
 * The client's view of an API failure. Every error response is RFC 9457 ProblemDetails extended with
 * `errorCode` (an i18n key) and `traceId` (the correlation id); field errors arrive under `errors`.
 */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  errorCode?: string;
  traceId?: string;
  errors?: Record<string, string[] | string>;
  /** A 423 says when the account unlocks, in whole seconds (the Retry-After header carries the same value). */
  retryAfterSeconds?: number;
}

export interface ApiErrorInit {
  status: number;
  errorCode: string;
  traceId?: string | null;
  fieldErrors?: Record<string, string[]>;
  detail?: string | null;
  retryAfterSeconds?: number | null;
}

export class ApiError extends Error {
  readonly status: number;
  readonly errorCode: string;
  readonly traceId: string | null;
  readonly fieldErrors: Record<string, string[]>;
  readonly detail: string | null;
  /** Seconds until the request may be repeated; null unless the server said so (a 423 lockout does). */
  readonly retryAfterSeconds: number | null;

  constructor(init: ApiErrorInit) {
    super(init.detail ?? init.errorCode);
    this.name = 'ApiError';
    this.status = init.status;
    this.errorCode = init.errorCode;
    this.traceId = init.traceId ?? null;
    this.fieldErrors = init.fieldErrors ?? {};
    this.detail = init.detail ?? null;
    this.retryAfterSeconds = init.retryAfterSeconds ?? null;
  }

  /** Status 0: the request never reached the server. */
  get isNetworkError(): boolean {
    return this.status === 0;
  }

  get isNotFound(): boolean {
    return this.status === 404;
  }

  get isUnauthorized(): boolean {
    return this.status === 401;
  }

  get isValidation(): boolean {
    return this.status === 400 && Object.keys(this.fieldErrors).length > 0;
  }

  /** Status 423: too many failed logins; `retryAfterSeconds` says for how long. */
  get isLocked(): boolean {
    return this.status === 423;
  }

  get isServerError(): boolean {
    return this.status >= 500;
  }
}

export function isApiError(value: unknown): value is ApiError {
  return value instanceof ApiError;
}

/** The error code used when the server answered without one, for example a bare 404 from a proxy. */
export function defaultErrorCode(status: number): string {
  switch (status) {
    case 400:
      return 'request.invalid';
    case 401:
      return 'auth.unauthorized';
    case 403:
      return 'auth.forbidden';
    case 404:
      return 'resource.not_found';
    case 429:
      return 'rate_limit.exceeded';
    default:
      return status >= 500 ? 'server.unhandled' : 'request.failed';
  }
}

/** Builds an ApiError from a parsed response body, tolerating bodies that are not ProblemDetails at all. */
export function apiErrorFromProblem(
  status: number,
  body: unknown,
  fallbackTraceId: string | null,
): ApiError {
  const problem = isRecord(body) ? (body as ProblemDetails) : {};

  return new ApiError({
    status,
    errorCode:
      typeof problem.errorCode === 'string' && problem.errorCode
        ? problem.errorCode
        : defaultErrorCode(status),
    traceId: typeof problem.traceId === 'string' ? problem.traceId : fallbackTraceId,
    fieldErrors: normalizeFieldErrors(problem.errors),
    detail: typeof problem.detail === 'string' ? problem.detail : null,
    retryAfterSeconds: Number.isFinite(problem.retryAfterSeconds)
      ? (problem.retryAfterSeconds as number)
      : null,
  });
}

function normalizeFieldErrors(errors: ProblemDetails['errors']): Record<string, string[]> {
  if (!isRecord(errors)) {
    return {};
  }

  const normalized: Record<string, string[]> = {};

  for (const [field, codes] of Object.entries(errors)) {
    if (Array.isArray(codes)) {
      normalized[field] = codes.filter((code): code is string => typeof code === 'string');
    } else if (typeof codes === 'string') {
      normalized[field] = [codes];
    }
  }

  return normalized;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}
