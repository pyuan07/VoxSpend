import { useCallback, useLayoutEffect, useRef } from "react";

/**
 * A function whose identity never changes but which always runs the latest `fn` (React 19's
 * `useEffectEvent` pattern). Use it for logic an effect calls but that shouldn't re-trigger the effect:
 * list the returned function in the dependency array; it never changes, so only the real triggers do.
 */
export function useLatestCallback<Args extends unknown[], Result>(
  fn: (...args: Args) => Result,
): (...args: Args) => Result {
  const latest = useRef(fn);
  // Layout effects run before regular effects, so effects in the same commit see the new `fn`
  useLayoutEffect(() => {
    latest.current = fn;
  });
  return useCallback((...args: Args) => latest.current(...args), []);
}
