import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { configureHttpClient, CORRELATION_ID_HEADER, request } from '@/api/http-client';
import { ApiError } from '@/lib/api-error';

// How `request` turns every kind of non-2xx answer into an ApiError. The happy path, the 400 with field
// errors, the two 401 flavours and the network failure live in http-client.test.ts.

function problem(status: number, body: unknown, headers: Record<string, string> = {}): Response {
  return new Response(typeof body === 'string' ? body : JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/problem+json', ...headers },
  });
}

async function failure(path = '/api/v1/probe'): Promise<ApiError> {
  const error = await request(path).catch((caught: unknown) => caught);
  expect(error).toBeInstanceOf(ApiError);
  return error as ApiError;
}

describe('request failures', () => {
  const fetchMock = vi.fn<(input: RequestInfo | URL, init?: RequestInit) => Promise<Response>>();
  const onUnauthorized = vi.fn();

  beforeEach(() => {
    fetchMock.mockReset();
    onUnauthorized.mockReset();
    vi.stubGlobal('fetch', fetchMock);
    configureHttpClient({ getAccessToken: () => 'token-123', onUnauthorized });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it.each([
    [403, 'auth.forbidden', { isUnauthorized: false, isServerError: false }],
    [404, 'category.not_found', { isNotFound: true }],
    [409, 'category.slug_taken', { isNotFound: false, isValidation: false }],
    [422, 'request.failed', { isValidation: false }],
    [429, 'rate_limit.exceeded', { isServerError: false }],
    [500, 'server.unhandled', { isServerError: true }],
  ])(
    'keeps the status, the server errorCode and the traceId of a %i and leaves the auth layer alone',
    async (status, errorCode, flags) => {
      fetchMock.mockResolvedValue(problem(status, { status, errorCode, traceId: `srv-${status}` }));

      const error = await failure();

      expect(error).toMatchObject({ status, errorCode, traceId: `srv-${status}`, ...flags });
      expect(error.isNetworkError).toBe(false);
      expect(onUnauthorized).not.toHaveBeenCalled();
    },
  );

  it('maps a 400 whose errors are strings and arrays onto one list per field', async () => {
    fetchMock.mockResolvedValue(
      problem(400, {
        errorCode: 'validation.failed',
        errors: { phone: ['booking.phone.invalid'], email: 'booking.email.invalid' },
      }),
    );

    const error = await failure();

    expect(error.isValidation).toBe(true);
    expect(error.fieldErrors).toEqual({
      phone: ['booking.phone.invalid'],
      email: ['booking.email.invalid'],
    });
  });

  it('uses the default code for a problem body without errorCode', async () => {
    fetchMock.mockResolvedValue(problem(429, { status: 429, title: 'Too Many Requests' }));

    expect((await failure()).errorCode).toBe('rate_limit.exceeded');
  });

  it('prefers the body traceId, then the response correlation header, then its own correlation id', async () => {
    fetchMock.mockResolvedValueOnce(
      problem(
        500,
        { errorCode: 'server.unhandled', traceId: 'body' },
        { [CORRELATION_ID_HEADER]: 'hdr' },
      ),
    );
    expect((await failure()).traceId).toBe('body');

    fetchMock.mockResolvedValueOnce(
      problem(500, { errorCode: 'server.unhandled' }, { [CORRELATION_ID_HEADER]: 'hdr' }),
    );
    expect((await failure()).traceId).toBe('hdr');

    fetchMock.mockResolvedValueOnce(problem(500, { errorCode: 'server.unhandled' }));
    const own = await failure();
    const sent = new Headers(fetchMock.mock.calls.at(-1)![1]?.headers).get(CORRELATION_ID_HEADER);
    expect(own.traceId).toBe(sent);
    expect(own.traceId).toMatch(/^[0-9a-f-]{36}$/);
  });

  it('treats a non-JSON body, such as a proxy error page, as a problem without details', async () => {
    fetchMock.mockResolvedValue(
      new Response('<html><body>502 Bad Gateway</body></html>', {
        status: 502,
        headers: { 'Content-Type': 'text/html', [CORRELATION_ID_HEADER]: 'proxy-1' },
      }),
    );

    const error = await failure();

    expect(error.status).toBe(502);
    expect(error.errorCode).toBe('server.unhandled');
    expect(error.isServerError).toBe(true);
    expect(error.traceId).toBe('proxy-1');
    expect(error.fieldErrors).toEqual({});
    expect(error.detail).toBeNull();
  });

  it('treats an empty error body the same way', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 404 }));

    const error = await failure();

    expect(error.isNotFound).toBe(true);
    expect(error.errorCode).toBe('resource.not_found');
    expect(error.traceId).toMatch(/^[0-9a-f-]{36}$/);
  });

  it('rethrows an aborted request as the same AbortError, never as an ApiError', async () => {
    const controller = new AbortController();
    fetchMock.mockImplementation(() =>
      Promise.reject(new DOMException('The operation was aborted.', 'AbortError')),
    );

    controller.abort();
    const error = await request('/api/v1/probe', { signal: controller.signal }).catch(
      (caught: unknown) => caught,
    );

    expect(error).toBeInstanceOf(DOMException);
    expect((error as DOMException).name).toBe('AbortError');
    expect(error).not.toBeInstanceOf(ApiError);
    expect(fetchMock.mock.calls[0]![1]?.signal).toBe(controller.signal);
  });

  it('maps every other thrown value to the network error', async () => {
    fetchMock.mockRejectedValue(new Error('socket hang up'));

    const error = await failure();

    expect(error.status).toBe(0);
    expect(error.isNetworkError).toBe(true);
    expect(error.errorCode).toBe('network.unreachable');
  });

  it('calls onUnauthorized only for a 401 that carried a token', async () => {
    fetchMock.mockImplementation(() =>
      Promise.resolve(problem(401, { errorCode: 'auth.unauthorized' })),
    );

    await failure('/api/v1/admin/photos');
    expect(onUnauthorized).toHaveBeenCalledTimes(1);

    configureHttpClient({ getAccessToken: () => null });
    await failure('/api/v1/auth/login');
    expect(onUnauthorized).toHaveBeenCalledTimes(1);
  });

  it('sends Accept, Accept-Language, the correlation id and the bearer token on a failing call too', async () => {
    fetchMock.mockResolvedValue(problem(403, { errorCode: 'auth.forbidden' }));

    await failure();

    const headers = new Headers(fetchMock.mock.calls[0]![1]?.headers);
    expect(headers.get('Accept')).toBe('application/json');
    expect(headers.get('Accept-Language')).toBe('he');
    expect(headers.get('Authorization')).toBe('Bearer token-123');
    expect(headers.get(CORRELATION_ID_HEADER)).toMatch(/^[0-9a-f-]{36}$/);
  });
});
