import { describe, expect, it } from 'vitest';

import { ApiError, apiErrorFromProblem, defaultErrorCode, isApiError } from '@/lib/api-error';

describe('apiErrorFromProblem', () => {
  it('reads errorCode, traceId and field errors from a validation problem', () => {
    const error = apiErrorFromProblem(
      400,
      {
        status: 400,
        errorCode: 'validation.failed',
        traceId: 'abc123',
        errors: { phone: ['booking.phone.invalid'], email: 'booking.email.invalid' },
      },
      'fallback',
    );

    expect(error).toBeInstanceOf(ApiError);
    expect(error.status).toBe(400);
    expect(error.errorCode).toBe('validation.failed');
    expect(error.traceId).toBe('abc123');
    expect(error.fieldErrors).toEqual({
      phone: ['booking.phone.invalid'],
      email: ['booking.email.invalid'],
    });
    expect(error.isValidation).toBe(true);
    expect(error.message).toBe('validation.failed');
    expect(error.name).toBe('ApiError');
  });

  it('keeps several codes per field and drops entries that are not strings', () => {
    const error = apiErrorFromProblem(
      400,
      {
        errorCode: 'validation.failed',
        errors: {
          fullName: ['booking.full_name.required', 'booking.full_name.too_long'],
          phone: [42, null, 'booking.phone.invalid'],
          email: 7,
        },
      },
      't',
    );

    expect(error.fieldErrors).toEqual({
      fullName: ['booking.full_name.required', 'booking.full_name.too_long'],
      phone: ['booking.phone.invalid'],
    });
  });

  it('is not a validation error when a 400 carries no field errors', () => {
    const noErrors = apiErrorFromProblem(400, { errorCode: 'request.invalid' }, 't');
    const errorsAsArray = apiErrorFromProblem(400, { errors: ['booking.phone.invalid'] }, 't');

    expect(noErrors.isValidation).toBe(false);
    expect(noErrors.fieldErrors).toEqual({});
    expect(errorsAsArray.isValidation).toBe(false);
    expect(errorsAsArray.errorCode).toBe('request.invalid');
  });

  it('keeps the business error code of a 404', () => {
    const error = apiErrorFromProblem(
      404,
      { errorCode: 'category.not_found', traceId: 't1' },
      'fallback',
    );

    expect(error.isNotFound).toBe(true);
    expect(error.errorCode).toBe('category.not_found');
  });

  it('exposes the detail as the message when the server sent one', () => {
    const error = apiErrorFromProblem(
      409,
      { errorCode: 'category.slug_taken', detail: 'The slug is in use.' },
      't',
    );

    expect(error.detail).toBe('The slug is in use.');
    expect(error.message).toBe('The slug is in use.');
    expect(error.isValidation).toBe(false);
    expect(error.isServerError).toBe(false);
  });

  it('reads the lockout length of a 423 and leaves it null for every other error', () => {
    const locked = apiErrorFromProblem(
      423,
      {
        errorCode: 'auth.locked',
        traceId: 't2',
        retryAfterSeconds: 90,
        lockedUntil: '2026-10-21T10:01:30.0000000Z',
      },
      'fallback',
    );

    expect(locked.isLocked).toBe(true);
    expect(locked.retryAfterSeconds).toBe(90);

    const unauthorized = apiErrorFromProblem(401, { errorCode: 'auth.invalid_credentials' }, 't');
    expect(unauthorized.isLocked).toBe(false);
    expect(unauthorized.isUnauthorized).toBe(true);
    expect(unauthorized.retryAfterSeconds).toBeNull();
  });

  it('ignores a lockout length that is not a finite number', () => {
    for (const retryAfterSeconds of ['90', null, Number.NaN, Number.POSITIVE_INFINITY]) {
      const error = apiErrorFromProblem(423, { errorCode: 'auth.locked', retryAfterSeconds }, 't');

      expect(error.retryAfterSeconds).toBeNull();
    }
  });

  it('falls back to a default code and the request correlation id when the body is not ProblemDetails', () => {
    const error = apiErrorFromProblem(500, '<html>Bad gateway</html>', 'corr-9');

    expect(error.errorCode).toBe('server.unhandled');
    expect(error.traceId).toBe('corr-9');
    expect(error.isServerError).toBe(true);
    expect(error.fieldErrors).toEqual({});
    expect(error.detail).toBeNull();
  });

  it('falls back when the body is missing, empty, an array or carries a blank errorCode', () => {
    expect(apiErrorFromProblem(404, undefined, 'c').errorCode).toBe('resource.not_found');
    expect(apiErrorFromProblem(404, undefined, 'c').traceId).toBe('c');
    expect(apiErrorFromProblem(429, {}, 'c').errorCode).toBe('rate_limit.exceeded');
    expect(apiErrorFromProblem(400, [], 'c').errorCode).toBe('request.invalid');
    expect(apiErrorFromProblem(403, { errorCode: '' }, 'c').errorCode).toBe('auth.forbidden');
    expect(apiErrorFromProblem(500, { errorCode: 7, traceId: 9 }, 'c')).toMatchObject({
      errorCode: 'server.unhandled',
      traceId: 'c',
    });
    expect(apiErrorFromProblem(503, {}, null).traceId).toBeNull();
  });

  it.each([
    [400, 'request.invalid'],
    [401, 'auth.unauthorized'],
    [403, 'auth.forbidden'],
    [404, 'resource.not_found'],
    [409, 'request.failed'],
    [422, 'request.failed'],
    [423, 'request.failed'],
    [429, 'rate_limit.exceeded'],
    [500, 'server.unhandled'],
    [502, 'server.unhandled'],
    [418, 'request.failed'],
  ])('maps status %i to the default code %s', (status, code) => {
    expect(defaultErrorCode(status)).toBe(code);
    expect(apiErrorFromProblem(status, {}, 'c').errorCode).toBe(code);
  });

  it('answers the status questions for each class of failure', () => {
    const of = (status: number) => apiErrorFromProblem(status, {}, 'c');

    expect(of(401).isUnauthorized).toBe(true);
    expect(of(403).isUnauthorized).toBe(false);
    expect(of(404).isNotFound).toBe(true);
    expect(of(409).isNotFound).toBe(false);
    expect(of(422).isValidation).toBe(false);
    expect(of(429).isServerError).toBe(false);
    expect(of(500).isServerError).toBe(true);
    expect(of(503).isServerError).toBe(true);
    expect(of(500).isNetworkError).toBe(false);
  });
});

describe('ApiError', () => {
  it('describes a request that never reached the server as a network error', () => {
    const error = new ApiError({ status: 0, errorCode: 'network.unreachable', traceId: 'own-id' });

    expect(error.isNetworkError).toBe(true);
    expect(error.isServerError).toBe(false);
    expect(error.traceId).toBe('own-id');
    expect(error.fieldErrors).toEqual({});
    expect(error.retryAfterSeconds).toBeNull();
    expect(error.message).toBe('network.unreachable');
  });

  it('is recognised by isApiError and plain errors are not', () => {
    expect(isApiError(new ApiError({ status: 500, errorCode: 'server.unhandled' }))).toBe(true);
    expect(isApiError(new Error('boom'))).toBe(false);
    expect(isApiError(null)).toBe(false);
    expect(isApiError({ status: 500, errorCode: 'server.unhandled' })).toBe(false);
  });
});
