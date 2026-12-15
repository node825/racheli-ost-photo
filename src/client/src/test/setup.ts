import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { afterEach } from 'vitest';

// Vitest runs without globals, so Testing Library cannot register its own cleanup; do it here.
afterEach(() => {
  cleanup();
});

// jsdom supplies AbortController while Node supplies Request and fetch, and Node's brand check rejects
// every jsdom signal. React Router's data router creates a Request per navigation with such a signal, so
// tests would fail before the first render. Signals are dropped in tests; nothing here observes aborts.
const NativeRequest = globalThis.Request;
const NativeFetch = globalThis.fetch;

function withoutSignal(init?: RequestInit): RequestInit | undefined {
  return init?.signal ? { ...init, signal: undefined } : init;
}

class CompatRequest extends NativeRequest {
  constructor(input: RequestInfo | URL, init?: RequestInit) {
    super(input, withoutSignal(init));
  }
}

globalThis.Request = CompatRequest;
globalThis.fetch = (input, init) => NativeFetch(input, withoutSignal(init));

// jsdom has no ResizeObserver, and Radix form controls (the Checkbox inside a <form>) measure themselves
// with one. Nothing in the tests depends on element sizes, so an observer that never reports is enough.
if (typeof globalThis.ResizeObserver === 'undefined') {
  class NoopResizeObserver implements ResizeObserver {
    observe(): void {}
    unobserve(): void {}
    disconnect(): void {}
  }

  globalThis.ResizeObserver = NoopResizeObserver;
}
