import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { UNDO_WINDOW_MS, cancelAllDeletes, cancelDelete, isDeletePending, scheduleDelete } from "./undoableDelete";

describe("undoable deletes", () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => {
    cancelAllDeletes();
    vi.useRealTimers();
  });

  it("runs the delete only after the undo window", () => {
    const commit = vi.fn();
    scheduleDelete("tx-1", commit);
    expect(isDeletePending("tx-1")).toBe(true);

    vi.advanceTimersByTime(UNDO_WINDOW_MS - 1);
    expect(commit).not.toHaveBeenCalled();

    vi.advanceTimersByTime(1);
    expect(commit).toHaveBeenCalledOnce();
    expect(isDeletePending("tx-1")).toBe(false);
  });

  it("undo cancels it", () => {
    const commit = vi.fn();
    scheduleDelete("tx-2", commit);

    expect(cancelDelete("tx-2")).toBe(true);
    vi.advanceTimersByTime(UNDO_WINDOW_MS * 2);
    expect(commit).not.toHaveBeenCalled();
    expect(isDeletePending("tx-2")).toBe(false);
  });

  it("undo after the window does nothing", () => {
    const commit = vi.fn();
    scheduleDelete("tx-3", commit, 10);
    vi.advanceTimersByTime(10);
    expect(cancelDelete("tx-3")).toBe(false);
    expect(commit).toHaveBeenCalledOnce();
  });

  it("scheduling the same key again restarts the window instead of deleting twice", () => {
    const first = vi.fn();
    const second = vi.fn();
    scheduleDelete("tx-4", first, 100);
    vi.advanceTimersByTime(60);
    scheduleDelete("tx-4", second, 100);
    vi.advanceTimersByTime(60);
    expect(first).not.toHaveBeenCalled();
    expect(second).not.toHaveBeenCalled();
    vi.advanceTimersByTime(40);
    expect(first).not.toHaveBeenCalled();
    expect(second).toHaveBeenCalledOnce();
  });

  it("cancelAllDeletes clears all pending deletes without invoking them", () => {
    const first = vi.fn();
    const second = vi.fn();
    scheduleDelete("tx-5", first, 100);
    scheduleDelete("tx-6", second, 100);

    cancelAllDeletes();

    expect(isDeletePending("tx-5")).toBe(false);
    expect(isDeletePending("tx-6")).toBe(false);
    vi.advanceTimersByTime(200);
    expect(first).not.toHaveBeenCalled();
    expect(second).not.toHaveBeenCalled();
  });
});
