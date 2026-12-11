/**
 * Deletes that wait a few seconds so the user can undo them from a toast.
 * Timers live at module level (not in a component), so a delete still goes through
 * if the user navigates to another page while the toast is showing. If the tab is
 * closed inside the window, the delete never happens: the safe way to fail.
 */
export const UNDO_WINDOW_MS = 6000;

const pending = new Map<string, ReturnType<typeof setTimeout>>();

export function scheduleDelete(key: string, commit: () => Promise<void> | void, delay = UNDO_WINDOW_MS): void {
  cancelDelete(key);
  pending.set(
    key,
    setTimeout(() => {
      pending.delete(key);
      void commit();
    }, delay)
  );
}

/** Returns true when the delete was still pending (and is now cancelled). */
export function cancelDelete(key: string): boolean {
  const timer = pending.get(key);
  if (timer === undefined) return false;
  clearTimeout(timer);
  pending.delete(key);
  return true;
}

/** Cancels all pending scheduled deletes (e.g. on sign-out). */
export function cancelAllDeletes(): void {
  for (const timer of pending.values()) {
    clearTimeout(timer);
  }
  pending.clear();
}

export const isDeletePending = (key: string): boolean => pending.has(key);
