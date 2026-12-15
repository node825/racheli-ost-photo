import { useEffect, useState } from 'react';

/**
 * Whole seconds left until `endsAt` (a `Date.now()` timestamp), re-rendering once a second and stopping at
 * zero. Null means there is nothing to count: the result is 0.
 *
 * The target is a point in time rather than a number of seconds so that two lockouts of the same length,
 * one after the other, still restart the count: the lockout end differs even when "900 seconds" repeats.
 * The remaining time is derived from the clock on every render, so the first render after a new target is
 * already right; the tick state only forces the re-renders.
 */
export function useCountdown(endsAt: number | null): number {
  const [, setTick] = useState(0);

  useEffect(() => {
    if (endsAt === null || secondsUntil(endsAt) === 0) {
      return undefined;
    }

    const timer = window.setInterval(() => {
      setTick((tick) => tick + 1);

      if (secondsUntil(endsAt) === 0) {
        window.clearInterval(timer);
      }
    }, 1000);

    return () => window.clearInterval(timer);
  }, [endsAt]);

  return secondsUntil(endsAt);
}

function secondsUntil(endsAt: number | null): number {
  return endsAt === null ? 0 : Math.max(0, Math.ceil((endsAt - Date.now()) / 1000));
}
