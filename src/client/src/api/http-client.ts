import i18next from '@/i18n';
import { ApiError, apiErrorFromProblem } from '@/lib/api-error';
import { apiUrlFor } from '@/lib/env';

/**
 * The one HTTP module: `request` over fetch, `upload` over XMLHttpRequest (only XHR reports
 * upload progress). Both add Authorization, Accept-Language and X-Correlation-Id, parse ProblemDetails
 * into ApiError, and tell the auth layer about 401s. Nothing else in the client talks to the server.
 */

export type QueryParams = Record<string, string | number | boolean | null | undefined>;

export interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  query?: QueryParams;
  body?: unknown;
  signal?: AbortSignal;
}

export interface UploadOptions {
  /** Called with a whole percent, 0 to 100, as the request body leaves the browser. */
  onProgress?: (percent: number) => void;
  signal?: AbortSignal;
}

interface HttpClientConfig {
  getAccessToken: () => string | null;
  onUnauthorized: () => void;
}

/** What every call starts with: the headers to send, the correlation id inside them and the token used. */
interface PreparedHeaders {
  headers: Record<string, string>;
  correlationId: string;
  token: string | null;
}

export const CORRELATION_ID_HEADER = 'X-Correlation-Id';

const config: HttpClientConfig = {
  getAccessToken: () => null,
  onUnauthorized: () => undefined,
};

/** Called once by the auth layer (stage 4) to plug in the token and the redirect to login. */
export function configureHttpClient(partial: Partial<HttpClientConfig>): void {
  Object.assign(config, partial);
}

export async function request<TResponse>(
  path: string,
  options: RequestOptions = {},
): Promise<TResponse> {
  const prepared = prepareHeaders();
  const headers = new Headers(prepared.headers);
  const body = serializeBody(options.body, headers);

  let response: Response;

  try {
    response = await fetch(buildUrl(path, options.query), {
      method: options.method ?? 'GET',
      headers,
      body,
      signal: options.signal,
    });
  } catch (error) {
    if (isAbortError(error)) {
      throw error;
    }

    throw networkError(prepared.correlationId);
  }

  if (!response.ok) {
    throw failureFrom(
      response.status,
      parseJson(await response.text()),
      response.headers.get(CORRELATION_ID_HEADER) ?? prepared.correlationId,
      prepared.token,
    );
  }

  if (response.status === 204 || response.status === 202) {
    return undefined as TResponse;
  }

  return (await response.json()) as TResponse;
}

/**
 * Posts a multipart form and reports upload progress. `fetch` cannot watch the request body leave the
 * browser, so this is the one place that uses XMLHttpRequest. Content-Type is left to the browser, which
 * adds the multipart boundary. Aborting through the signal rejects with the same AbortError fetch throws.
 */
export function upload<TResponse>(
  path: string,
  formData: FormData,
  options: UploadOptions = {},
): Promise<TResponse> {
  return new Promise<TResponse>((resolve, reject) => {
    const { signal, onProgress } = options;

    if (signal?.aborted) {
      reject(abortError());
      return;
    }

    const prepared = prepareHeaders();
    const xhr = new XMLHttpRequest();
    xhr.open('POST', buildUrl(path));

    for (const [name, value] of Object.entries(prepared.headers)) {
      xhr.setRequestHeader(name, value);
    }

    const abort = () => xhr.abort();
    signal?.addEventListener('abort', abort, { once: true });
    const finish = () => signal?.removeEventListener('abort', abort);

    xhr.upload.onprogress = (event) => {
      if (event.lengthComputable && event.total > 0 && onProgress) {
        onProgress(Math.round((event.loaded / event.total) * 100));
      }
    };

    xhr.onload = () => {
      finish();
      const body = parseJson(xhr.responseText);

      if (xhr.status < 200 || xhr.status >= 300) {
        reject(
          failureFrom(
            xhr.status,
            body,
            xhr.getResponseHeader(CORRELATION_ID_HEADER) ?? prepared.correlationId,
            prepared.token,
          ),
        );
        return;
      }

      resolve(body as TResponse);
    };

    xhr.onerror = () => {
      finish();
      reject(networkError(prepared.correlationId));
    };

    xhr.onabort = () => {
      finish();
      reject(abortError());
    };

    xhr.send(formData);
  });
}

/** The headers every call carries. The token is returned too, because a 401 means something else without one. */
function prepareHeaders(): PreparedHeaders {
  const correlationId = crypto.randomUUID();
  const token = config.getAccessToken();
  const headers: Record<string, string> = {
    Accept: 'application/json',
    'Accept-Language': i18next.language,
    [CORRELATION_ID_HEADER]: correlationId,
  };

  if (token) {
    headers.Authorization = `Bearer ${token}`;
  }

  return { headers, correlationId, token };
}

/**
 * The ApiError for a non-2xx answer. Only a request that carried a token can mean "the session has ended":
 * a 401 from the login form itself is a wrong password, and that error belongs to the form.
 */
function failureFrom(
  status: number,
  body: unknown,
  traceId: string,
  token: string | null,
): ApiError {
  const apiError = apiErrorFromProblem(status, body, traceId);

  if (status === 401 && token) {
    config.onUnauthorized();
  }

  return apiError;
}

/** Status 0: the request never reached the server, so our own correlation id is the only trace there is. */
function networkError(correlationId: string): ApiError {
  return new ApiError({ status: 0, errorCode: 'network.unreachable', traceId: correlationId });
}

function isAbortError(error: unknown): boolean {
  return error instanceof DOMException && error.name === 'AbortError';
}

/** The same error fetch throws for an aborted request, so callers treat both paths alike. */
function abortError(): DOMException {
  return new DOMException('The request was aborted.', 'AbortError');
}

function buildUrl(path: string, query?: QueryParams): string {
  const url = new URL(apiUrlFor(path));

  for (const [key, value] of Object.entries(query ?? {})) {
    if (value !== undefined && value !== null && value !== '') {
      url.searchParams.set(key, String(value));
    }
  }

  return url.toString();
}

function serializeBody(body: unknown, headers: Headers): BodyInit | undefined {
  if (body === undefined) {
    return undefined;
  }

  if (body instanceof FormData) {
    return body;
  }

  headers.set('Content-Type', 'application/json');
  return JSON.stringify(body);
}

/** The JSON in a response text, or undefined when there is none (a 204) or it is not JSON (a proxy page). */
function parseJson(text: string): unknown {
  if (!text) {
    return undefined;
  }

  try {
    return JSON.parse(text) as unknown;
  } catch {
    return undefined;
  }
}
