import { beforeEach, describe, expect, it } from 'vitest';

import { AUTH_STORAGE_KEY, readStoredAuth } from '@/stores/auth-storage';
import { isSessionActive, useAuthStore } from '@/stores/auth.store';

const HOUR = 60 * 60 * 1000;
const inAnHour = new Date(Date.now() + HOUR).toISOString();
const anHourAgo = new Date(Date.now() - HOUR).toISOString();

function stored(storage: Storage): unknown {
  const raw = storage.getItem(AUTH_STORAGE_KEY);
  return raw === null ? null : JSON.parse(raw);
}

describe('auth store', () => {
  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    useAuthStore.getState().signOut();
  });

  it('keeps a remember-me session in localStorage and not in sessionStorage', () => {
    useAuthStore.getState().signIn({ accessToken: 'jwt', expiresAt: inAnHour }, true);

    expect(useAuthStore.getState()).toMatchObject({
      accessToken: 'jwt',
      expiresAt: inAnHour,
      rememberMe: true,
    });
    expect(stored(localStorage)).toEqual({ accessToken: 'jwt', expiresAt: inAnHour });
    expect(stored(sessionStorage)).toBeNull();
  });

  it('keeps a session without remember-me in sessionStorage and not in localStorage', () => {
    useAuthStore.getState().signIn({ accessToken: 'jwt', expiresAt: inAnHour }, false);

    expect(useAuthStore.getState().rememberMe).toBe(false);
    expect(stored(sessionStorage)).toEqual({ accessToken: 'jwt', expiresAt: inAnHour });
    expect(stored(localStorage)).toBeNull();
  });

  it('moves the session when a new sign-in makes the other remember-me choice', () => {
    useAuthStore.getState().signIn({ accessToken: 'first', expiresAt: inAnHour }, true);
    useAuthStore.getState().signIn({ accessToken: 'second', expiresAt: inAnHour }, false);

    expect(stored(localStorage)).toBeNull();
    expect(stored(sessionStorage)).toEqual({ accessToken: 'second', expiresAt: inAnHour });
  });

  it('clears the store and both storages on sign-out', () => {
    useAuthStore.getState().signIn({ accessToken: 'jwt', expiresAt: inAnHour }, true);
    sessionStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify({ accessToken: 'x', expiresAt: 'y' }));

    useAuthStore.getState().signOut();

    expect(useAuthStore.getState()).toMatchObject({
      accessToken: null,
      expiresAt: null,
      rememberMe: false,
    });
    expect(stored(localStorage)).toBeNull();
    expect(stored(sessionStorage)).toBeNull();
  });

  it('restores a saved session at startup and tells remember-me from where it was found', () => {
    localStorage.setItem(
      AUTH_STORAGE_KEY,
      JSON.stringify({ accessToken: 'a', expiresAt: inAnHour }),
    );
    expect(readStoredAuth()).toEqual({ accessToken: 'a', expiresAt: inAnHour, rememberMe: true });

    localStorage.clear();
    sessionStorage.setItem(
      AUTH_STORAGE_KEY,
      JSON.stringify({ accessToken: 'b', expiresAt: inAnHour }),
    );
    expect(readStoredAuth()).toEqual({ accessToken: 'b', expiresAt: inAnHour, rememberMe: false });
  });

  it('ignores storage content that is not a session', () => {
    localStorage.setItem(AUTH_STORAGE_KEY, '{not json');
    expect(readStoredAuth()).toBeNull();

    localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify({ accessToken: 42 }));
    expect(readStoredAuth()).toBeNull();
  });

  describe('isSessionActive', () => {
    it('is false without a token', () => {
      expect(isSessionActive({ accessToken: null, expiresAt: inAnHour })).toBe(false);
    });

    it('is false once the expiry has passed', () => {
      expect(isSessionActive({ accessToken: 'jwt', expiresAt: anHourAgo })).toBe(false);
    });

    it('is true before the expiry', () => {
      expect(isSessionActive({ accessToken: 'jwt', expiresAt: inAnHour })).toBe(true);
    });

    it('compares against the given clock', () => {
      const later = Date.now() + 2 * HOUR;
      expect(isSessionActive({ accessToken: 'jwt', expiresAt: inAnHour }, later)).toBe(false);
    });

    it('is false when the expiry cannot be parsed', () => {
      expect(isSessionActive({ accessToken: 'jwt', expiresAt: 'someday' })).toBe(false);
    });
  });
});
