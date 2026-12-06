import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { act, cleanup, renderHook } from "@testing-library/react";
import { useQuickAddStore } from "@/stores/quickAddStore";
import { JUST_SAVED_MS, useJustSaved } from "./useJustSaved";

describe("useJustSaved", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    useQuickAddStore.setState({ savedAt: 0, lastSavedIds: [] });
  });
  afterEach(() => {
    cleanup();
    vi.useRealTimers();
  });

  it("is empty before anything is saved", () => {
    const { result } = renderHook(() => useJustSaved());
    expect(result.current.size).toBe(0);
  });

  it("holds the saved ids for a moment, then clears", () => {
    const { result } = renderHook(() => useJustSaved());
    act(() => useQuickAddStore.getState().markSaved([4, 7]));
    expect([...result.current]).toEqual([4, 7]);
    act(() => vi.advanceTimersByTime(JUST_SAVED_MS));
    expect(result.current.size).toBe(0);
  });

  it("ignores a save that is already old when the list mounts", () => {
    useQuickAddStore.setState({ savedAt: Date.now() - JUST_SAVED_MS - 1, lastSavedIds: [1] });
    const { result } = renderHook(() => useJustSaved());
    expect(result.current.size).toBe(0);
  });
});
