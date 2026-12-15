import { act, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { useCountdown } from '@/hooks/useCountdown';

describe('useCountdown', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('returns 0 when there is nothing to count', () => {
    const { result } = renderHook(() => useCountdown(null));

    expect(result.current).toBe(0);
    expect(vi.getTimerCount()).toBe(0);
  });

  it('counts whole seconds down once a second and stops at zero', () => {
    const endsAt = Date.now() + 3000;
    const { result } = renderHook(() => useCountdown(endsAt));

    expect(result.current).toBe(3);

    act(() => {
      vi.advanceTimersByTime(1000);
    });
    expect(result.current).toBe(2);

    act(() => {
      vi.advanceTimersByTime(2000);
    });
    expect(result.current).toBe(0);
    expect(vi.getTimerCount()).toBe(0);
  });

  it('restarts when the target changes', () => {
    const { result, rerender } = renderHook((endsAt: number | null) => useCountdown(endsAt), {
      initialProps: Date.now() + 2000,
    });

    act(() => {
      vi.advanceTimersByTime(2000);
    });
    expect(result.current).toBe(0);

    rerender(Date.now() + 60_000);
    expect(result.current).toBe(60);

    act(() => {
      vi.advanceTimersByTime(1000);
    });
    expect(result.current).toBe(59);
  });

  it('clears its timer when unmounted', () => {
    const { unmount } = renderHook(() => useCountdown(Date.now() + 10_000));

    unmount();

    expect(vi.getTimerCount()).toBe(0);
  });
});
