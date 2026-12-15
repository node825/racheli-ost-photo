import { describe, expect, it } from 'vitest';

import { emptyLoginForm, isLoginField, loginSchema } from '@/schemas/login.schema';

const valid = { email: 'admin@example.com', password: 'correct horse', rememberMe: false };

function messagesOf(values: unknown): string[] {
  const result = loginSchema.safeParse(values);
  return result.success ? [] : result.error.issues.map((issue) => issue.message);
}

describe('loginSchema', () => {
  it('accepts valid credentials and trims the email', () => {
    const result = loginSchema.safeParse({ ...valid, email: ' Admin@example.com ' });

    expect(result.success).toBe(true);
    expect(result.success ? result.data.email : null).toBe('Admin@example.com');
  });

  it('reports the shared required codes for the empty form', () => {
    const messages = messagesOf(emptyLoginForm);

    expect(messages).toContain('auth.email.required');
    expect(messages).toContain('auth.password.required');
  });

  it('treats a whitespace-only email as missing, before judging its shape', () => {
    expect(messagesOf({ ...valid, email: '   ' })[0]).toBe('auth.email.required');
  });

  it.each(['racheli', 'racheli@', '@example.com', 'racheli example.com'])(
    'rejects email %s with the shared code',
    (email) => {
      expect(messagesOf({ ...valid, email })).toContain('auth.email.invalid');
    },
  );

  it('rejects an email over 200 characters', () => {
    const email = `${'a'.repeat(190)}@example.com`;

    expect(messagesOf({ ...valid, email })).toContain('auth.email.too_long');
  });

  it('keeps the password exactly as typed, spaces included', () => {
    const result = loginSchema.safeParse({ ...valid, password: ' pass word ' });

    expect(result.success ? result.data.password : null).toBe(' pass word ');
  });

  it('starts with remember-me off', () => {
    expect(emptyLoginForm.rememberMe).toBe(false);
    expect(loginSchema.safeParse(emptyLoginForm).success).toBe(false);
  });

  it('knows which server field names belong to the form', () => {
    expect(isLoginField('email')).toBe(true);
    expect(isLoginField('password')).toBe(true);
    expect(isLoginField('traceId')).toBe(false);
  });
});
