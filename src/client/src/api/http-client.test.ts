import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { configureHttpClient, CORRELATION_ID_HEADER, request, upload } from '@/api/http-client';
import { ApiError } from '@/lib/api-error';
import { FakeXmlHttpRequest } from '@/test/fake-xhr';

function response(body: unknown, status: number, headers: Record<string, string> = {}): Response {
  return new Response(body === undefined ? null : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/problem+json', ...headers },
  });
}

describe('request', () => {
  const fetchMock = vi.fn<(input: RequestInfo | URL, init?: RequestInit) => Promise<Response>>();

  beforeEach(() => {
    fetchMock.mockReset();
    vi.stubGlobal('fetch', fetchMock);
    configureHttpClient({ getAccessToken: () => null, onUnauthorized: () => undefined });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('sends Accept-Language and a correlation id, appends query parameters and parses JSON', async () => {
    fetchMock.mockResolvedValue(
      response({ ok: true }, 200, { 'Content-Type': 'application/json' }),
    );

    const result = await request<{ ok: boolean }>('/api/v1/probe', {
      query: { lang: 'en', page: 2, skip: undefined },
    });

    expect(result).toEqual({ ok: true });
    const [url, init] = fetchMock.mock.calls[0]!;
    expect(String(url)).toBe('http://localhost:5000/api/v1/probe?lang=en&page=2');
    const headers = new Headers(init?.headers);
    expect(headers.get('Accept-Language')).toBe('he');
    expect(headers.get(CORRELATION_ID_HEADER)).toMatch(/^[0-9a-f-]{36}$/);
  });

  it('turns a ProblemDetails response into an ApiError with field errors and the server traceId', async () => {
    fetchMock.mockResolvedValue(
      response(
        {
          status: 400,
          errorCode: 'validation.failed',
          traceId: 'srv-1',
          errors: { phone: ['booking.phone.invalid'] },
        },
        400,
      ),
    );

    const failure = await request('/api/v1/booking-requests', {
      method: 'POST',
      body: { phone: '1' },
    }).catch((error: unknown) => error);

    expect(failure).toBeInstanceOf(ApiError);
    const apiError = failure as ApiError;
    expect(apiError.status).toBe(400);
    expect(apiError.errorCode).toBe('validation.failed');
    expect(apiError.traceId).toBe('srv-1');
    expect(apiError.fieldErrors).toEqual({ phone: ['booking.phone.invalid'] });
    expect(new Headers(fetchMock.mock.calls[0]![1]?.headers).get('Content-Type')).toBe(
      'application/json',
    );
  });

  it('adds the bearer token from the configured getter and reports a 401 to the auth layer', async () => {
    const onUnauthorized = vi.fn();
    configureHttpClient({ getAccessToken: () => 'token-123', onUnauthorized });
    fetchMock.mockResolvedValue(response({ status: 401, errorCode: 'auth.unauthorized' }, 401));

    await expect(request('/api/v1/admin/dashboard')).rejects.toMatchObject({
      status: 401,
      errorCode: 'auth.unauthorized',
    });

    expect(new Headers(fetchMock.mock.calls[0]![1]?.headers).get('Authorization')).toBe(
      'Bearer token-123',
    );
    expect(onUnauthorized).toHaveBeenCalledTimes(1);
  });

  it('sends no Authorization header while nobody is signed in', async () => {
    fetchMock.mockResolvedValue(response([], 200, { 'Content-Type': 'application/json' }));

    await request('/api/v1/categories');

    expect(new Headers(fetchMock.mock.calls[0]![1]?.headers).has('Authorization')).toBe(false);
  });

  it('keeps a 401 from an anonymous request, such as a wrong password, away from the auth layer', async () => {
    const onUnauthorized = vi.fn();
    configureHttpClient({ getAccessToken: () => null, onUnauthorized });
    fetchMock.mockResolvedValue(
      response({ status: 401, errorCode: 'auth.invalid_credentials' }, 401),
    );

    await expect(
      request('/api/v1/auth/login', {
        method: 'POST',
        body: { email: 'admin@example.com', password: 'wrong' },
      }),
    ).rejects.toMatchObject({ status: 401, errorCode: 'auth.invalid_credentials' });

    expect(onUnauthorized).not.toHaveBeenCalled();
  });

  it('maps a network failure to status 0 with its own correlation id as traceId', async () => {
    fetchMock.mockRejectedValue(new TypeError('Failed to fetch'));

    const failure = (await request('/api/v1/categories').catch(
      (error: unknown) => error,
    )) as ApiError;

    expect(failure.isNetworkError).toBe(true);
    expect(failure.errorCode).toBe('network.unreachable');
    expect(failure.traceId).toMatch(/^[0-9a-f-]{36}$/);
  });

  it.each([202, 204])('returns undefined for a %i response with no body', async (status) => {
    fetchMock.mockResolvedValue(new Response(null, { status }));

    await expect(
      request('/api/v1/client-logs', { method: 'POST', body: {} }),
    ).resolves.toBeUndefined();
  });
});

describe('upload', () => {
  beforeEach(() => {
    FakeXmlHttpRequest.reset();
    vi.stubGlobal('XMLHttpRequest', FakeXmlHttpRequest);
    configureHttpClient({ getAccessToken: () => null, onUnauthorized: () => undefined });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  function form(): FormData {
    const formData = new FormData();
    formData.append('categoryId', 'c1');
    return formData;
  }

  it('posts the form with the shared headers and the bearer token, leaving Content-Type to the browser', async () => {
    configureHttpClient({ getAccessToken: () => 'token-123', onUnauthorized: () => undefined });
    const formData = form();

    const pending = upload<{ ok: boolean }>('/api/v1/admin/photos', formData);
    const xhr = FakeXmlHttpRequest.last;

    expect(xhr.method).toBe('POST');
    expect(xhr.url).toBe('http://localhost:5000/api/v1/admin/photos');
    expect(xhr.requestHeaders).toMatchObject({
      Accept: 'application/json',
      'Accept-Language': 'he',
      Authorization: 'Bearer token-123',
    });
    expect(xhr.requestHeaders[CORRELATION_ID_HEADER]).toMatch(/^[0-9a-f-]{36}$/);
    expect(xhr.requestHeaders).not.toHaveProperty('Content-Type');
    expect(xhr.sentBody).toBe(formData);

    xhr.respond(201, { ok: true });
    await expect(pending).resolves.toEqual({ ok: true });
  });

  it('reports upload progress as whole percents', async () => {
    const onProgress = vi.fn<(percent: number) => void>();

    const pending = upload('/api/v1/admin/photos', form(), { onProgress });
    const xhr = FakeXmlHttpRequest.last;
    xhr.progress(1, 3);
    xhr.progress(3, 3);
    xhr.respond(201, []);
    await pending;

    expect(onProgress.mock.calls.map(([percent]) => percent)).toEqual([33, 100]);
  });

  it('turns a 400 ProblemDetails into an ApiError with field errors and the server traceId', async () => {
    const pending = upload('/api/v1/admin/photos', form());
    FakeXmlHttpRequest.last.respond(400, {
      status: 400,
      errorCode: 'validation.failed',
      traceId: 'srv-2',
      errors: { files: ['photo.file.unsupported'] },
    });

    const failure = (await pending.catch((error: unknown) => error)) as ApiError;

    expect(failure).toBeInstanceOf(ApiError);
    expect(failure.status).toBe(400);
    expect(failure.errorCode).toBe('validation.failed');
    expect(failure.traceId).toBe('srv-2');
    expect(failure.fieldErrors).toEqual({ files: ['photo.file.unsupported'] });
  });

  it('reports a 401 on an upload that carried a token to the auth layer', async () => {
    const onUnauthorized = vi.fn();
    configureHttpClient({ getAccessToken: () => 'expired', onUnauthorized });

    const pending = upload('/api/v1/admin/photos', form());
    FakeXmlHttpRequest.last.respond(401, { status: 401, errorCode: 'auth.unauthorized' });

    await expect(pending).rejects.toMatchObject({ status: 401, errorCode: 'auth.unauthorized' });
    expect(onUnauthorized).toHaveBeenCalledTimes(1);
  });

  it('maps a network failure to status 0 with its own correlation id as traceId', async () => {
    const pending = upload('/api/v1/admin/photos', form());
    const xhr = FakeXmlHttpRequest.last;
    xhr.fail();

    const failure = (await pending.catch((error: unknown) => error)) as ApiError;

    expect(failure.isNetworkError).toBe(true);
    expect(failure.errorCode).toBe('network.unreachable');
    expect(failure.traceId).toBe(xhr.requestHeaders[CORRELATION_ID_HEADER]);
  });

  it('aborts through the signal and rejects with the same AbortError fetch throws', async () => {
    const controller = new AbortController();

    const pending = upload('/api/v1/admin/photos', form(), { signal: controller.signal });
    controller.abort();

    const failure = await pending.catch((error: unknown) => error);

    expect(failure).toBeInstanceOf(DOMException);
    expect((failure as DOMException).name).toBe('AbortError');
  });
});
